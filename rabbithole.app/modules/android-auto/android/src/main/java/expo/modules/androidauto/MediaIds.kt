package expo.modules.androidauto

/**
 * The ids of everything the car can browse or play. A song's id carries where it was picked from
 * (song:{id}|in:album:{albumId}), so playing it queues the rest of that album or playlist after it
 */
internal object MediaIds {
  const val ROOT = "root"
  const val HOME = "tab:home"
  const val PLAYLISTS = "tab:playlists"
  const val ALBUMS = "tab:albums"
  const val LIKED = "tab:liked"
  const val RESUME = "resume"
  const val SHUFFLE_LIBRARY = "shuffle:Library"
  const val SHUFFLE_LIKED = "shuffle:Liked"

  private const val ALBUM = "album:"
  private const val PLAYLIST = "playlist:"
  private const val SONG = "song:"
  private const val CONTEXT = "|in:"
  private const val LIKED_CONTEXT = "liked"

  fun album(albumId: String) = "$ALBUM$albumId"

  fun playlist(playlistId: String) = "$PLAYLIST$playlistId"

  fun song(songId: String) = "$SONG$songId"

  fun songInAlbum(songId: String, albumId: String) = "$SONG$songId$CONTEXT${album(albumId)}"

  fun songInPlaylist(songId: String, playlistId: String) = "$SONG$songId$CONTEXT${playlist(playlistId)}"

  fun songInLiked(songId: String) = "$SONG$songId$CONTEXT$LIKED_CONTEXT"

  fun parse(mediaId: String): Parsed = when {
    mediaId == RESUME -> Parsed.Resume
    mediaId == SHUFFLE_LIBRARY -> Parsed.Shuffle("Library")
    mediaId == SHUFFLE_LIKED -> Parsed.Shuffle("Liked")
    mediaId.startsWith(ALBUM) -> Parsed.Album(mediaId.removePrefix(ALBUM))
    mediaId.startsWith(PLAYLIST) -> Parsed.Playlist(mediaId.removePrefix(PLAYLIST))
    mediaId.startsWith(SONG) -> parseSong(mediaId.removePrefix(SONG))
    else -> Parsed.Unknown
  }

  /** The song a queue item plays, whatever context its id carries */
  fun songId(mediaId: String): String? = (parse(mediaId) as? Parsed.Song)?.songId

  private fun parseSong(rest: String): Parsed {
    val songId = rest.substringBefore(CONTEXT)
    val context = rest.substringAfter(CONTEXT, "")

    return when {
      context.startsWith(ALBUM) -> Parsed.Song(songId, Parsed.Album(context.removePrefix(ALBUM)))
      context.startsWith(PLAYLIST) -> Parsed.Song(songId, Parsed.Playlist(context.removePrefix(PLAYLIST)))
      context == LIKED_CONTEXT -> Parsed.Song(songId, Parsed.Liked)
      else -> Parsed.Song(songId, null)
    }
  }

  sealed interface Parsed {
    data object Resume : Parsed
    data object Liked : Parsed
    data object Unknown : Parsed
    data class Shuffle(val source: String) : Parsed
    data class Album(val albumId: String) : Parsed
    data class Playlist(val playlistId: String) : Parsed
    data class Song(val songId: String, val context: Parsed?) : Parsed
  }
}
