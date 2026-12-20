import { downloadManager } from '@/downloads/downloadManager'
import { withPendingAudiobookProgress, withPendingEpisodeProgress } from '@/downloads/pendingProgress'
import { isUnreachableError } from '@/helpers/api/apiClient'
import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { AudiobookSummaryItem, GetAudiobooksDto } from '@/interfaces/api/audiobooks/GetAudiobooksDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { GetPodcastDto } from '@/interfaces/api/podcasts/GetPodcastDto'
import { GetPodcastsDto, PodcastSummaryItem } from '@/interfaces/api/podcasts/GetPodcastsDto'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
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

export const downloadedAudiobook = (audiobookId: number): GetAudiobookDto | undefined => {
  const collection = downloadManager.getCollection('audiobook', String(audiobookId))
  return collection?.kind === 'audiobook' ? collection.audiobook : undefined
}

/** Downloaded books, with the places kept on the device, for the audiobooks page offline */
export const downloadedAudiobooks = (): GetAudiobooksDto | undefined => {
  const books = downloadManager.getCollections()
    .flatMap((collection) => (collection.kind === 'audiobook' ? [withPendingAudiobookProgress(collection.audiobook, downloadManager.getSpokenProgress())] : []))

  if (books.length === 0) {
    return undefined
  }

  const summary = (book: GetAudiobookDto): AudiobookSummaryItem => ({
    id: book.id,
    title: book.title,
    author: book.author,
    coverArtId: book.coverArtId,
    durationSeconds: book.durationSeconds,
    listenedSeconds: book.listenedSeconds,
    isFinished: book.isFinished,
  })
  const byAuthorThenTitle = (a: GetAudiobookDto, b: GetAudiobookDto) =>
    (a.author ?? '').localeCompare(b.author ?? '', undefined, { sensitivity: 'base' }) || a.title.localeCompare(b.title, undefined, { sensitivity: 'base' })

  return {
    isEnabled: true,
    inProgress: books.filter((book) => book.resumePartId !== null && !book.isFinished).map(summary),
    audiobooks: [...books].sort(byAuthorThenTitle).map(summary),
  }
}

/** Downloaded episodes, newest first, with the places kept on the device */
const downloadedEpisodes = (): PodcastEpisodeItem[] => downloadManager.getCollections()
  .flatMap((collection) => (collection.kind === 'episode' ? [withPendingEpisodeProgress(collection.episode, downloadManager.getSpokenProgress())] : []))
  .sort((a, b) => Date.parse(b.publishedAt) - Date.parse(a.publishedAt))

/**
 * A podcast's page offline: the episodes downloaded from it. Only an episode is kept, not its podcast, so the page
 * has the podcast's name and artwork but not its description
 */
export const downloadedPodcast = (podcastId: number): GetPodcastDto | undefined => {
  const episodes = downloadedEpisodes().filter((episode) => episode.podcastId === podcastId)

  if (episodes.length === 0) {
    return undefined
  }

  return {
    id: podcastId,
    feedUrl: '',
    title: episodes[0].podcastTitle,
    author: null,
    description: null,
    websiteUrl: null,
    coverArtId: episodes[0].coverArtId,
    isSubscribed: true,
    lastRefreshedAt: new Date(0).toISOString(),
    episodes,
  }
}

/** The podcasts page offline: the podcasts episodes were downloaded from, and those episodes */
export const downloadedPodcasts = (): GetPodcastsDto | undefined => {
  const episodes = downloadedEpisodes()

  if (episodes.length === 0) {
    return undefined
  }

  const podcasts = new Map<number, PodcastSummaryItem>()

  for (const episode of episodes) {
    const podcast = podcasts.get(episode.podcastId) ?? {
      id: episode.podcastId,
      title: episode.podcastTitle,
      author: null,
      coverArtId: episode.coverArtId,
      unplayedCount: 0,
      latestEpisodeAt: episode.publishedAt,
    }
    podcasts.set(episode.podcastId, { ...podcast, unplayedCount: podcast.unplayedCount + (episode.isPlayed ? 0 : 1) })
  }

  return {
    canSearch: false,
    podcasts: [...podcasts.values()].sort((a, b) => a.title.localeCompare(b.title, undefined, { sensitivity: 'base' })),
    inProgress: episodes.filter((episode) => episode.positionSeconds > 0 && !episode.isPlayed),
    latest: episodes,
  }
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
