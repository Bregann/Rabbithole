package expo.modules.androidauto

import android.content.Context
import android.os.Bundle
import android.util.Log
import androidx.media3.common.MediaItem
import androidx.media3.common.MediaMetadata
import androidx.media3.session.LibraryResult
import androidx.media3.session.MediaLibraryService.LibraryParams
import androidx.media3.session.MediaLibraryService.MediaLibrarySession
import androidx.media3.session.MediaSession
import androidx.media3.session.MediaSession.MediaItemsWithStartPosition
import androidx.media3.session.SessionError
import com.google.common.collect.ImmutableList
import com.google.common.util.concurrent.Futures
import com.google.common.util.concurrent.ListenableFuture
import com.google.common.util.concurrent.ListeningExecutorService
import java.util.concurrent.ConcurrentHashMap

/**
 * What the car browses, searches and plays. Every call to Rabbithole runs on the background executor; the
 * results come back as futures, as Media3 expects
 */
internal class CarLibraryCallback(
  private val context: Context,
  private val api: RabbitholeApi,
  private val executor: ListeningExecutorService
) : MediaLibrarySession.Callback {
  private val items = CarMediaItems(context, api)

  /** Songs the car has been shown, so a song picked from search results or the queue can be played by id */
  private val seenSongs = ConcurrentHashMap<String, CarSong>()
  private val searchResults = ConcurrentHashMap<String, CarSearchResult>()

  override fun onConnect(session: MediaSession, controller: MediaSession.ControllerInfo): MediaSession.ConnectionResult {
    if (session.isAutoCompanionController(controller) || session.isAutomotiveController(controller)) {
      CarBridge.carConnected()
    }

    return super.onConnect(session, controller)
  }

  override fun onGetLibraryRoot(
    session: MediaLibrarySession,
    browser: MediaSession.ControllerInfo,
    params: LibraryParams?
  ): ListenableFuture<LibraryResult<MediaItem>> {
    val extras = Bundle().apply {
      putBoolean(SEARCH_SUPPORTED, true)
      putInt(androidx.media3.session.MediaConstants.EXTRAS_KEY_CONTENT_STYLE_BROWSABLE, CarMediaItems.GRID)
      putInt(androidx.media3.session.MediaConstants.EXTRAS_KEY_CONTENT_STYLE_PLAYABLE, CarMediaItems.LIST)
    }
    val root = items.folder(MediaIds.ROOT, "Rabbithole", MediaMetadata.MEDIA_TYPE_FOLDER_MIXED)
    return Futures.immediateFuture(LibraryResult.ofItem(root, LibraryParams.Builder().setExtras(extras).build()))
  }

  override fun onGetItem(
    session: MediaLibrarySession,
    browser: MediaSession.ControllerInfo,
    mediaId: String
  ): ListenableFuture<LibraryResult<MediaItem>> {
    val tab = tabs().firstOrNull { it.mediaId == mediaId }
    val song = MediaIds.songId(mediaId)?.let(seenSongs::get)

    return Futures.immediateFuture(
      when {
        tab != null -> LibraryResult.ofItem(tab, null)
        song != null -> LibraryResult.ofItem(items.song(song, mediaId, browser.packageName), null)
        else -> LibraryResult.ofError(SessionError.ERROR_BAD_VALUE)
      }
    )
  }

  override fun onGetChildren(
    session: MediaLibrarySession,
    browser: MediaSession.ControllerInfo,
    parentId: String,
    page: Int,
    pageSize: Int,
    params: LibraryParams?
  ): ListenableFuture<LibraryResult<ImmutableList<MediaItem>>> {
    if (parentId == MediaIds.ROOT) {
      return Futures.immediateFuture(LibraryResult.ofItemList(tabs(), params))
    }

    return library(params) {
      paged(children(parentId, browser.packageName), page, pageSize)
    }
  }

  override fun onSearch(
    session: MediaLibrarySession,
    browser: MediaSession.ControllerInfo,
    query: String,
    params: LibraryParams?
  ): ListenableFuture<LibraryResult<Void>> {
    executor.submit {
      try {
        val result = api.search(query)
        searchResults[query] = result
        session.notifySearchResultChanged(browser, query, result.songs.size + result.albums.size, params)
      } catch (e: Exception) {
        Log.w(TAG, "Search failed", e)
        session.notifySearchResultChanged(browser, query, 0, params)
      }
    }

    return Futures.immediateFuture(LibraryResult.ofVoid())
  }

  override fun onGetSearchResult(
    session: MediaLibrarySession,
    browser: MediaSession.ControllerInfo,
    query: String,
    page: Int,
    pageSize: Int,
    params: LibraryParams?
  ): ListenableFuture<LibraryResult<ImmutableList<MediaItem>>> = library(params) {
    val result = searchResults.remove(query) ?: api.search(query)
    remember(result.songs)
    val found = result.songs.map { items.song(it, MediaIds.song(it.id), browser.packageName) } +
      result.albums.map { items.album(it, browser.packageName, "Albums") }
    paged(found, page, pageSize)
  }

  /** The car picked something to play: work out the whole queue it starts */
  override fun onSetMediaItems(
    mediaSession: MediaSession,
    controller: MediaSession.ControllerInfo,
    mediaItems: MutableList<MediaItem>,
    startIndex: Int,
    startPositionMs: Long
  ): ListenableFuture<MediaItemsWithStartPosition> = playback(mediaSession, controller) {
    val single = mediaItems.singleOrNull()

    if (single != null) {
      queueFor(single)
    } else {
      // A whole queue handed over (another controller restoring its own): play the songs it names
      val songs = mediaItems.mapNotNull { MediaIds.songId(it.mediaId)?.let(seenSongs::get) }
      MediaItemsWithStartPosition(songs.map(items::playable), startIndex.coerceIn(0, maxOf(0, songs.size - 1)), maxOf(0, startPositionMs))
    }
  }

  override fun onAddMediaItems(
    mediaSession: MediaSession,
    controller: MediaSession.ControllerInfo,
    mediaItems: MutableList<MediaItem>
  ): ListenableFuture<MutableList<MediaItem>> = executor.submit<MutableList<MediaItem>> {
    mediaItems.flatMap { item ->
      // "Add to queue" on one song adds that song, not the album it was picked from
      val song = MediaIds.songId(item.mediaId)?.let(seenSongs::get)
      if (song != null) listOf(items.playable(song)) else queueFor(item).mediaItems
    }.toMutableList()
  }

  /** Bluetooth play pressed with nothing loaded, or the car asking what to show: carry on with the saved queue */
  override fun onPlaybackResumption(
    mediaSession: MediaSession,
    controller: MediaSession.ControllerInfo,
    isForPlayback: Boolean
  ): ListenableFuture<MediaItemsWithStartPosition> = playback(mediaSession, controller) {
    CarBridge.awaitHandOver(context)?.let(::resumeFrom) ?: resume()
  }

  private fun tabs(): List<MediaItem> = listOf(
    items.folder(MediaIds.HOME, "Home", MediaMetadata.MEDIA_TYPE_FOLDER_MIXED, CarMediaItems.GRID),
    items.folder(MediaIds.PLAYLISTS, "Playlists", MediaMetadata.MEDIA_TYPE_FOLDER_PLAYLISTS, CarMediaItems.LIST),
    items.folder(MediaIds.ALBUMS, "Albums", MediaMetadata.MEDIA_TYPE_FOLDER_ALBUMS, CarMediaItems.GRID),
    items.folder(MediaIds.LIKED, "Liked", MediaMetadata.MEDIA_TYPE_PLAYLIST, CarMediaItems.LIST)
  )

  private fun children(parentId: String, browserPackage: String): List<MediaItem> = when (parentId) {
    MediaIds.HOME -> home(browserPackage)
    MediaIds.PLAYLISTS -> api.playlists().map { items.playlist(it, browserPackage) }
    MediaIds.ALBUMS -> api.recentAlbums().map { items.album(it, browserPackage) }
    MediaIds.LIKED -> remember(api.likedSongs()).map { items.song(it, MediaIds.songInLiked(it.id), browserPackage) }
    else -> when (val parsed = MediaIds.parse(parentId)) {
      is MediaIds.Parsed.Album ->
        remember(api.albumSongs(parsed.albumId)).map { items.song(it, MediaIds.songInAlbum(it.id, parsed.albumId), browserPackage) }
      is MediaIds.Parsed.Playlist ->
        remember(api.playlistSongs(parsed.playlistId)).map { items.song(it, MediaIds.songInPlaylist(it.id, parsed.playlistId), browserPackage) }
      else -> throw CarNotFoundException(parentId)
    }
  }

  private fun home(browserPackage: String): List<MediaItem> {
    val home = api.home()
    val actions = listOf(
      items.action(MediaIds.RESUME, "Carry on listening", "Your queue", browserPackage),
      items.action(MediaIds.SHUFFLE_LIBRARY, "Shuffle your library", "Songs from everything", browserPackage),
      items.action(MediaIds.SHUFFLE_LIKED, "Shuffle liked songs", "Songs you've liked", browserPackage)
    )

    return actions +
      home.recentlyPlayed.map { items.recent(it, browserPackage, "Recently played") } +
      home.recentlyAdded.map { items.album(it, browserPackage, "Recently added") }
  }

  private fun queueFor(item: MediaItem): MediaItemsWithStartPosition {
    val voiceQuery = item.requestMetadata.searchQuery

    if (item.mediaId.isEmpty() && voiceQuery != null) {
      return voiceSearch(voiceQuery)
    }

    return when (val parsed = MediaIds.parse(item.mediaId)) {
      MediaIds.Parsed.Resume -> resume()
      is MediaIds.Parsed.Shuffle -> start(api.shuffle(parsed.source))
      is MediaIds.Parsed.Album -> startAlbum(parsed.albumId, null)
      is MediaIds.Parsed.Playlist -> startPlaylist(parsed.playlistId, null)
      is MediaIds.Parsed.Song -> when (val songContext = parsed.context) {
        is MediaIds.Parsed.Album -> startAlbum(songContext.albumId, parsed.songId)
        is MediaIds.Parsed.Playlist -> startPlaylist(songContext.playlistId, parsed.songId)
        MediaIds.Parsed.Liked -> start(api.likedSongs(), parsed.songId)
        else -> start(listOfNotNull(seenSongs[parsed.songId]))
      }
      else -> throw CarNotFoundException(item.mediaId)
    }
  }

  /** "Hey Google, play Paper Boats on Rabbithole": songs that match first, then the best album */
  private fun voiceSearch(query: String): MediaItemsWithStartPosition {
    if (query.isBlank()) {
      return start(api.shuffle("Library"))
    }

    val result = api.search(query)
    val album = result.albums.firstOrNull()

    return when {
      result.songs.isNotEmpty() -> start(result.songs)
      album != null -> startAlbum(album.id, null)
      else -> throw CarNotFoundException(query)
    }
  }

  private fun resume(): MediaItemsWithStartPosition = resumeFrom(api.playQueue())

  private fun resumeFrom(queue: CarPlayQueue): MediaItemsWithStartPosition {
    val index = queue.songs.indexOfFirst { it.id == queue.currentSongId }
    return start(queue.songs, startSongId = null, startIndex = maxOf(0, index), positionMs = if (index >= 0) queue.positionMs else 0)
  }

  private fun startAlbum(albumId: String, songId: String?): MediaItemsWithStartPosition {
    val queue = start(api.albumSongs(albumId), songId)
    recordPlay("Album", albumId)
    return queue
  }

  private fun startPlaylist(playlistId: String, songId: String?): MediaItemsWithStartPosition {
    val queue = start(api.playlistSongs(playlistId), songId)
    recordPlay("Playlist", playlistId)
    return queue
  }

  /** Shows it in the app's "Recently played", off the car's thread */
  private fun recordPlay(kind: String, id: String) {
    executor.submit {
      try {
        api.recordPlay(kind, id)
      } catch (e: Exception) {
        Log.w(TAG, "Couldn't record the play", e)
      }
    }
  }

  private fun start(songs: List<CarSong>, startSongId: String? = null, startIndex: Int = 0, positionMs: Long = 0): MediaItemsWithStartPosition {
    if (songs.isEmpty()) {
      throw CarNotFoundException("songs")
    }

    remember(songs)
    val index = startSongId?.let { id -> songs.indexOfFirst { it.id == id } }?.takeIf { it >= 0 } ?: startIndex
    return MediaItemsWithStartPosition(songs.map(items::playable), index.coerceIn(0, songs.size - 1), positionMs)
  }

  private fun remember(songs: List<CarSong>): List<CarSong> {
    if (seenSongs.size > MAX_SEEN_SONGS) {
      seenSongs.clear()
    }
    songs.forEach { seenSongs[it.id] = it }
    return songs
  }

  private fun library(
    params: LibraryParams?,
    load: () -> ImmutableList<MediaItem>
  ): ListenableFuture<LibraryResult<ImmutableList<MediaItem>>> =
    executor.submit<LibraryResult<ImmutableList<MediaItem>>> {
      try {
        LibraryResult.ofItemList(load(), params)
      } catch (e: Exception) {
        LibraryResult.ofError(sessionError(e))
      }
    }

  /** Starts playback work; a failure is shown on the car's screen, then fails the future so nothing plays */
  private fun playback(
    session: MediaSession,
    controller: MediaSession.ControllerInfo,
    load: () -> MediaItemsWithStartPosition
  ): ListenableFuture<MediaItemsWithStartPosition> =
    executor.submit<MediaItemsWithStartPosition> {
      try {
        load()
      } catch (e: Exception) {
        session.sendError(controller, sessionError(e))
        throw e
      }
    }

  private fun sessionError(e: Exception): SessionError {
    Log.w(TAG, "Car request failed", e)
    return when (e) {
      is CarSignedOutException -> SessionError(SessionError.ERROR_SESSION_AUTHENTICATION_EXPIRED, e.message ?: "")
      is CarNotFoundException -> SessionError(SessionError.ERROR_BAD_VALUE, "Nothing to play there")
      else -> SessionError(SessionError.ERROR_IO, "Can't reach Rabbithole")
    }
  }

  private companion object {
    const val TAG = "RabbitholeCar"
    const val SEARCH_SUPPORTED = "android.media.browse.SEARCH_SUPPORTED"
    const val MAX_SEEN_SONGS = 5000

    fun <T> paged(list: List<T>, page: Int, pageSize: Int): ImmutableList<T> {
      val from = page.toLong() * pageSize
      if (from >= list.size) {
        return ImmutableList.of()
      }
      val to = minOf(list.size.toLong(), from + pageSize).toInt()
      return ImmutableList.copyOf(list.subList(from.toInt(), to))
    }
  }
}
