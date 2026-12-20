import { downloadManager } from '@/downloads/downloadManager'
import { isUnreachableError } from '@/helpers/api/apiClient'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { LIKED_DOWNLOAD_ID } from '@/interfaces/downloads/DownloadedCollection'
import { QueryFunctionContext } from '@tanstack/react-query'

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

/**
 * Fetches a page, or gives its downloaded copy when the server can't be reached. A page opened before the downloads
 * finished loading (just after starting with no connection) has no initial data, so its fetch falls back here. A page
 * that already has data (saved from the server, which may be newer than the download) keeps it: the error is passed on
 * rather than the download replacing it and being marked fresh
 */
export const fetchOrDownloaded = async <T>(
  fetch: () => Promise<T>,
  downloaded: () => T | undefined,
  context: Pick<QueryFunctionContext, 'client' | 'queryKey'>
): Promise<T> => {
  try {
    return await fetch()
  } catch (error) {
    if (isUnreachableError(error) && context.client.getQueryData(context.queryKey) === undefined) {
      await downloadManager.load()
      const copy = downloaded()

      if (copy !== undefined) {
        return copy
      }
    }

    throw error
  }
}
