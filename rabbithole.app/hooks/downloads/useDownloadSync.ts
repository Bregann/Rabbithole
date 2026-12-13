import { downloadManager } from '@/downloads/downloadManager'
import { albumDownload, likedDownload, playlistDownload } from '@/downloads/downloadedCollections'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { albumQuery, fetchQueryData, likedSongsQuery, playlistQuery } from '@/helpers/api/queryHelper'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { QueryClient, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'

const loadCollection = (queryClient: QueryClient, collection: DownloadedCollection): Promise<unknown> => {
  switch (collection.kind) {
    case 'album':
      return fetchQueryData(queryClient, albumQuery(collection.id))
    case 'playlist':
      return fetchQueryData(queryClient, playlistQuery(collection.id))
    case 'liked':
      return fetchQueryData(queryClient, likedSongsQuery())
  }
}

/**
 * Fetches a download's page again; the cache listener below passes the fresh data on. A failed fetch (no connection)
 * is ignored so the rest still sync and the download stays as it is.
 */
const fetchFresh = (queryClient: QueryClient, collection: DownloadedCollection) =>
  loadCollection(queryClient, collection).catch(() => undefined)

/**
 * Keeps downloads in step with Navidrome for the signed-in user: on start each one's page is fetched again, and any
 * time an album, playlist or the liked songs come back from the server (a page opened, a song liked or added), a
 * download of it follows: new songs download and removed ones are deleted. Songs that failed are tried again.
 * Without a connection the fetches fail quietly and the downloads stay as they are.
 */
export function useDownloadSync(username: string) {
  const queryClient = useQueryClient()

  useEffect(() => {
    let stopped = false

    const unsubscribe = queryClient.getQueryCache().subscribe((event) => {
      if (event.type !== 'updated' || event.action.type !== 'success') {
        return
      }

      const [key, id] = event.query.queryKey as [string, string | undefined]
      const data = event.query.state.data

      if (key === QueryKeys.Album && id !== undefined) {
        void downloadManager.refresh(albumDownload(data as GetAlbumDto, 0))
      } else if (key === QueryKeys.Playlist && id !== undefined) {
        void downloadManager.refresh(playlistDownload(data as GetPlaylistDto, 0))
      } else if (key === QueryKeys.LikedSongs) {
        void downloadManager.refresh(likedDownload(data as GetLikedSongsDto, 0))
      }
    })

    const syncAll = async () => {
      await downloadManager.setUser(username)

      for (const collection of downloadManager.getCollections()) {
        if (stopped) {
          return
        }

        await fetchFresh(queryClient, collection)
      }

      if (!stopped && downloadManager.hasFailures()) {
        await downloadManager.retry()
      }
    }

    void syncAll()

    return () => {
      stopped = true
      unsubscribe()
    }
  }, [queryClient, username])
}
