package expo.modules.androidauto

import android.content.Context
import android.net.Uri
import android.os.Bundle
import androidx.media3.common.MediaItem
import androidx.media3.common.MediaMetadata
import androidx.media3.session.MediaConstants

/**
 * Turns Rabbithole's albums, playlists and songs into the MediaItems the car shows. Every cover goes through
 * CarArtworkProvider, with read permission granted to the browser asking
 */
internal class CarMediaItems(private val context: Context, private val api: RabbitholeApi) {
  fun folder(mediaId: String, title: String, mediaType: Int, style: Int? = null): MediaItem =
    MediaItem.Builder()
      .setMediaId(mediaId)
      .setMediaMetadata(
        MediaMetadata.Builder()
          .setTitle(title)
          .setIsBrowsable(true)
          .setIsPlayable(false)
          .setMediaType(mediaType)
          .setExtras(style?.let(::childStyle))
          .build()
      )
      .build()

  /** Something the car plays straight away, like "Shuffle your library" */
  fun action(mediaId: String, title: String, subtitle: String, browserPackage: String?, coverArtId: String? = null): MediaItem =
    MediaItem.Builder()
      .setMediaId(mediaId)
      .setMediaMetadata(
        MediaMetadata.Builder()
          .setTitle(title)
          .setSubtitle(subtitle)
          .setIsBrowsable(false)
          .setIsPlayable(true)
          .setMediaType(MediaMetadata.MEDIA_TYPE_PLAYLIST)
          .setArtworkUri(artwork(coverArtId, browserPackage))
          .build()
      )
      .build()

  fun album(album: CarAlbum, browserPackage: String?, group: String? = null): MediaItem =
    collection(MediaIds.album(album.id), album.name, album.artistName, MediaMetadata.MEDIA_TYPE_ALBUM, album.coverArtId, browserPackage, group)

  fun playlist(playlist: CarPlaylist, browserPackage: String?): MediaItem =
    collection(
      MediaIds.playlist(playlist.id),
      playlist.name,
      if (playlist.songCount == 1) "1 song" else "${playlist.songCount} songs",
      MediaMetadata.MEDIA_TYPE_PLAYLIST,
      playlist.coverArtId,
      browserPackage
    )

  fun recent(recent: CarRecent, browserPackage: String?, group: String): MediaItem =
    collection(
      if (recent.isPlaylist) MediaIds.playlist(recent.id) else MediaIds.album(recent.id),
      recent.name,
      recent.subtitle,
      if (recent.isPlaylist) MediaMetadata.MEDIA_TYPE_PLAYLIST else MediaMetadata.MEDIA_TYPE_ALBUM,
      recent.coverArtId,
      browserPackage,
      group
    )

  /** A song in a list the car browses; mediaId says where it was picked from */
  fun song(song: CarSong, mediaId: String, browserPackage: String?): MediaItem =
    MediaItem.Builder()
      .setMediaId(mediaId)
      .setMediaMetadata(songMetadata(song, artwork(song.coverArtId, browserPackage)))
      .build()

  /** A song the player can stream. The car's own media app reads the cover from the session, so no grant is needed */
  fun playable(song: CarSong): MediaItem =
    MediaItem.Builder()
      .setMediaId(MediaIds.song(song.id))
      .setUri(api.streamUrl(song.id))
      .setMediaMetadata(songMetadata(song, artwork(song.coverArtId, null)))
      .build()

  private fun collection(
    mediaId: String,
    title: String,
    subtitle: String,
    mediaType: Int,
    coverArtId: String?,
    browserPackage: String?,
    group: String? = null
  ): MediaItem =
    MediaItem.Builder()
      .setMediaId(mediaId)
      .setMediaMetadata(
        MediaMetadata.Builder()
          .setTitle(title)
          .setSubtitle(subtitle)
          .setIsBrowsable(true)
          // Albums and playlists play from the top when the car offers a play button on them
          .setIsPlayable(true)
          .setMediaType(mediaType)
          .setArtworkUri(artwork(coverArtId, browserPackage))
          .setExtras(group?.let { Bundle().apply { putString(MediaConstants.EXTRAS_KEY_CONTENT_STYLE_GROUP_TITLE, it) } })
          .build()
      )
      .build()

  private fun songMetadata(song: CarSong, artworkUri: Uri?): MediaMetadata =
    MediaMetadata.Builder()
      .setTitle(song.title)
      .setArtist(song.artistName)
      .setSubtitle(song.artistName)
      .setAlbumTitle(song.albumName)
      .setDurationMs(song.durationSeconds * 1000L)
      .setArtworkUri(artworkUri)
      .setIsBrowsable(false)
      .setIsPlayable(true)
      .setMediaType(MediaMetadata.MEDIA_TYPE_MUSIC)
      .build()

  private fun artwork(coverArtId: String?, browserPackage: String?): Uri? {
    coverArtId ?: return null
    val uri = CarArtworkProvider.uri(context, coverArtId)
    CarArtworkProvider.grant(context, uri, browserPackage)
    return uri
  }

  companion object {
    const val GRID = MediaConstants.EXTRAS_VALUE_CONTENT_STYLE_GRID_ITEM
    const val LIST = MediaConstants.EXTRAS_VALUE_CONTENT_STYLE_LIST_ITEM

    /** How the car lays out a folder's children: covers in a grid, songs in a list */
    private fun childStyle(style: Int): Bundle = Bundle().apply {
      putInt(MediaConstants.EXTRAS_KEY_CONTENT_STYLE_BROWSABLE, style)
      putInt(MediaConstants.EXTRAS_KEY_CONTENT_STYLE_PLAYABLE, MediaConstants.EXTRAS_VALUE_CONTENT_STYLE_LIST_ITEM)
    }
  }
}
