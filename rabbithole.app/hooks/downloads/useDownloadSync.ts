import { downloadManager } from '@/downloads/downloadManager'
import { albumDownload, audiobookDownload, episodeDownload, likedDownload, playlistDownload } from '@/downloads/downloadedCollections'
import { spokenProgressQueue } from '@/downloads/spokenProgressQueue'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { connectionStatus } from '@/helpers/api/connectionStatus'
import { albumQuery, audiobookQuery, fetchQueryData, likedSongsQuery, playlistQuery, podcastQuery } from '@/helpers/api/queryHelper'
import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { GetPodcastDto } from '@/interfaces/api/podcasts/GetPodcastDto'
import { DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { QueryClient, onlineManager, useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'

// How often places listened to offline are tried again while any are waiting to be sent
const PLACES_RETRY_MS = 60 * 1000

const loadCollection = (queryClient: QueryClient, collection: DownloadedCollection): Promise<unknown> => {
  switch (collection.kind) {
    case 'album':
      return fetchQueryData(queryClient, albumQuery(collection.id))
    case 'playlist':
      return fetchQueryData(queryClient, playlistQuery(collection.id))
    case 'liked':
      return fetchQueryData(queryClient, likedSongsQuery())
    case 'audiobook':
      return fetchQueryData(queryClient, audiobookQuery(Number(collection.id)))
    case 'episode':
      return fetchQueryData(queryClient, podcastQuery(collection.episode.podcastId))
  }
}

/** The page a download is synced from: several episodes of one podcast share its page */
const pageKey = (collection: DownloadedCollection) =>
  collection.kind === 'episode' ? `podcast:${collection.episode.podcastId}` : `${collection.kind}:${collection.id}`

/**
 * Fetches a download's page again; the cache listener below passes the fresh data on. A failed fetch (no connection)
 * is ignored so the rest still sync and the download stays as it is.
 */
const fetchFresh = (queryClient: QueryClient, collection: DownloadedCollection) =>
  loadCollection(queryClient, collection).catch(() => undefined)

/**
 * Keeps downloads in step with the server for the signed-in user: on start each one's page is fetched again, and any
 * time an album, playlist or the liked songs come back from the server (a page opened, a song liked or added), a
 * download of it follows: new songs download and removed ones are deleted. Songs that failed are tried again.
 * Without a connection the fetches fail quietly and the downloads stay as they are. Places in episodes and audiobooks
 * listened to offline are sent on start and whenever the server can be reached again.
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
      } else if (key === QueryKeys.Audiobook && id !== undefined) {
        void downloadManager.refresh(audiobookDownload(data as GetAudiobookDto, 0))
      } else if (key === QueryKeys.Podcast && id !== undefined) {
        // An episode that's left the feed stays downloaded as it was
        (data as GetPodcastDto).episodes.forEach((episode) => void downloadManager.refresh(episodeDownload(episode, 0)))
      }
    })

    // Places listened to without a connection go to the server once it's back, and their pages show the server's again
    const sendPlaces = () => spokenProgressQueue.flush()
      .then((keys) => keys.forEach((key) => queryClient.invalidateQueries({ queryKey: [key] })))
      .catch(() => {})
    let ready = false
    let wasOffline = connectionStatus.isOffline()
    const unsubscribeConnection = connectionStatus.subscribe(() => {
      const offline = connectionStatus.isOffline()

      // The server answers again: pages showing their downloaded copy (fresh for a minute, so they wouldn't refetch
      // themselves) load the server's
      if (ready && wasOffline && !offline) {
        void queryClient.invalidateQueries()
        void sendPlaces()
      }

      wasOffline = offline
    })
    // The browser says when the connection is back; sending the places then is what finds out the server answers
    const unsubscribeOnline = onlineManager.subscribe((online) => {
      if (ready && online) {
        void sendPlaces()
      }
    })
    // Android has no such signal, and nothing may ask the server anything while downloads play: keep trying
    const retryPlaces = setInterval(() => {
      if (ready && Object.keys(spokenProgressQueue.pending()).length > 0) {
        void sendPlaces()
      }
    }, PLACES_RETRY_MS)

    const syncAll = async () => {
      // Before anything is sent: places kept for someone else who used this device are cleared with their downloads
      await downloadManager.setUser(username)

      if (stopped) {
        return
      }

      ready = true
      spokenProgressQueue.start()
      await sendPlaces()
      const synced = new Set<string>()

      for (const collection of downloadManager.getCollections()) {
        if (stopped) {
          return
        }

        if (!synced.has(pageKey(collection))) {
          synced.add(pageKey(collection))
          await fetchFresh(queryClient, collection)
        }
      }

      if (!stopped && downloadManager.hasFailures()) {
        await downloadManager.retry()
      }
    }

    void syncAll()

    return () => {
      stopped = true
      spokenProgressQueue.stop()
      unsubscribe()
      unsubscribeConnection()
      unsubscribeOnline()
      clearInterval(retryPlaces)
    }
  }, [queryClient, username])
}
