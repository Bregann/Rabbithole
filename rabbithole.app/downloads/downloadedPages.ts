import { downloadManager } from '@/downloads/downloadManager'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { LIKED_DOWNLOAD_ID } from '@/interfaces/downloads/DownloadedCollection'

/**
 * A downloaded page's data, which its query starts from: the page opens straight away (and without a connection),
 * then shows the server's version once it's fetched. Undefined when it isn't downloaded.
 */

export const downloadedAlbum = (albumId: string): GetAlbumDto | undefined => {
  const collection = downloadManager.getCollection('album', albumId)
  return collection?.kind === 'album' ? collection.album : undefined
}

export const downloadedPlaylist = (playlistId: string): GetPlaylistDto | undefined => {
  const collection = downloadManager.getCollection('playlist', playlistId)
  return collection?.kind === 'playlist' ? collection.playlist : undefined
}

export const downloadedLikedSongs = (): GetLikedSongsDto | undefined => {
  const collection = downloadManager.getCollection('liked', LIKED_DOWNLOAD_ID)
  return collection?.kind === 'liked' ? collection.liked : undefined
}
