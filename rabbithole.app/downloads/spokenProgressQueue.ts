import { downloadManager } from '@/downloads/downloadManager'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient, isUnreachableError } from '@/helpers/api/apiClient'
import { SaveAudiobookProgressRequest } from '@/interfaces/api/audiobooks/SaveAudiobookProgressRequest'
import { SaveEpisodeProgressRequest } from '@/interfaces/api/podcasts/SaveEpisodeProgressRequest'
import { PendingSpokenProgress } from '@/interfaces/downloads/PendingSpokenProgress'

type SpokenKind = PendingSpokenProgress['kind']

/**
 * Saves the listener's place in podcast episodes and audiobook parts. A place that can't reach the server (no
 * connection, e.g. a downloaded book on a plane) is kept on the device with the downloads, shown on the book's or
 * podcast's page in place of the server's, and sent once the server can be reached again.
 */

/** Posts the place; resolves with the pages to refresh once it's saved */
const post = async (mediaId: string, kind: SpokenKind, positionSeconds: number): Promise<QueryKeys[]> => {
  if (kind === 'AudiobookPart') {
    const request: SaveAudiobookProgressRequest = { partId: mediaId, positionSeconds }
    await authApiClient.post('/api/Audiobooks/SaveProgress', request)
    return [QueryKeys.Audiobooks, QueryKeys.Audiobook]
  }

  const request: SaveEpisodeProgressRequest = { episodeId: mediaId, positionSeconds }
  await authApiClient.post('/api/Podcasts/SaveEpisodeProgress', request)
  return [QueryKeys.Podcasts, QueryKeys.Podcast]
}

/** Drops a kept place, unless a newer one has replaced it since */
const forget = (mediaId: string, savedAt?: number) => downloadManager.updateSpokenProgress((current) => {
  if (current[mediaId] === undefined || (savedAt !== undefined && current[mediaId].savedAt !== savedAt)) {
    return current
  }

  const { [mediaId]: _sent, ...rest } = current
  return rest
})

const hasPending = () => Object.keys(downloadManager.getSpokenProgress()).length > 0

let flushing: Promise<QueryKeys[]> | null = null

/**
 * Sends the kept places, oldest first, and resolves with the pages to refresh. Stops at the first that can't reach
 * the server; one the server turns down (the episode has gone) is dropped
 */
const flush = (): Promise<QueryKeys[]> => {
  flushing ??= (async () => {
    const keys = new Set<QueryKeys>()

    try {
      await downloadManager.load()
      const pending = Object.entries(downloadManager.getSpokenProgress()).sort(([, a], [, b]) => a.savedAt - b.savedAt)

      for (const [mediaId, place] of pending) {
        try {
          (await post(mediaId, place.kind, place.positionSeconds)).forEach((key) => keys.add(key))
        } catch (error) {
          if (isUnreachableError(error)) {
            break
          }
        }

        await forget(mediaId, place.savedAt)
      }
    } finally {
      flushing = null
    }

    return [...keys]
  })()

  return flushing
}

export const spokenProgressQueue = {
  /**
   * Saves a place: sent straight away, or kept until it can be. Resolves with the pages to refresh once it's on the
   * server, or rejects when it couldn't be sent
   */
  save: async (mediaId: string, kind: SpokenKind, positionSeconds: number): Promise<QueryKeys[]> => {
    try {
      const keys = await post(mediaId, kind, positionSeconds)

      if (downloadManager.getSpokenProgress()[mediaId] !== undefined) {
        await forget(mediaId)
      }

      // Reaching the server means any places kept while it couldn't be reached can go too
      if (hasPending()) {
        void flush()
      }

      return keys
    } catch (error) {
      if (isUnreachableError(error)) {
        await downloadManager.updateSpokenProgress((current) => ({ ...current, [mediaId]: { kind, positionSeconds, savedAt: Date.now() } }))
      }

      throw error
    }
  },
  flush,
  /** The places not yet on the server, by media id */
  pending: (): Record<string, PendingSpokenProgress> => downloadManager.getSpokenProgress(),
}
