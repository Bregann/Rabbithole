import { downloadManager } from '@/downloads/downloadManager'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient, isUnreachableError } from '@/helpers/api/apiClient'
import { SaveAudiobookProgressRequest } from '@/interfaces/api/audiobooks/SaveAudiobookProgressRequest'
import { SaveEpisodeProgressRequest } from '@/interfaces/api/podcasts/SaveEpisodeProgressRequest'
import { PendingSpokenProgress } from '@/interfaces/downloads/PendingSpokenProgress'
import axios from 'axios'

type SpokenKind = PendingSpokenProgress['kind']

/**
 * Saves the listener's place in podcast episodes and audiobook parts. A place that can't reach the server (no
 * connection, e.g. a downloaded book on a plane) is kept on the device with the downloads, shown on the book's or
 * podcast's page in place of the server's, and sent once the server can be reached again.
 */

/**
 * Posts the place; resolves with the pages to refresh once it's saved. A kept place says when it was reached, so the
 * server ignores it if the place has moved on since (listened to on another device)
 */
const post = async (mediaId: string, kind: SpokenKind, positionSeconds: number, savedAt?: number): Promise<QueryKeys[]> => {
  const listenedAt = savedAt === undefined ? null : new Date(savedAt).toISOString()

  if (kind === 'AudiobookPart') {
    const request: SaveAudiobookProgressRequest = { partId: mediaId, positionSeconds, listenedAt }
    await authApiClient.post('/api/Audiobooks/SaveProgress', request)
    return [QueryKeys.Audiobooks, QueryKeys.Audiobook]
  }

  const request: SaveEpisodeProgressRequest = { episodeId: mediaId, positionSeconds, listenedAt }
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

/** The server turned the place down for good (the episode or book has gone): sending it again won't help */
const isRejected = (error: unknown) =>
  axios.isAxiosError(error) && (error.response?.status === 400 || error.response?.status === 404)

const hasPending = () => Object.keys(downloadManager.getSpokenProgress()).length > 0

// Kept places belong to the user the downloads belong to: nothing is sent until the signed-in user's downloads have
// loaded (and another user's places have been cleared with theirs)
let ready = false
let flushing: Promise<QueryKeys[]> | null = null

/**
 * Sends the kept places, oldest first, and resolves with the pages to refresh. Stops at the first that fails for a
 * reason that may pass (no connection, the server down, signed out) to try again later; one the server turns down
 * for good is dropped
 */
const flush = (): Promise<QueryKeys[]> => {
  if (!ready) {
    return Promise.resolve([])
  }

  flushing ??= (async () => {
    const keys = new Set<QueryKeys>()

    try {
      const order = Object.entries(downloadManager.getSpokenProgress())
        .sort(([, a], [, b]) => a.savedAt - b.savedAt)
        .map(([mediaId]) => mediaId)

      for (const mediaId of order) {
        // Read again each time: a save while this runs may have sent a newer place, or replaced this one
        const place = downloadManager.getSpokenProgress()[mediaId]

        if (!ready || place === undefined) {
          continue
        }

        try {
          (await post(mediaId, place.kind, place.positionSeconds, place.savedAt)).forEach((key) => keys.add(key))
        } catch (error) {
          if (!isRejected(error)) {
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
  /** Lets kept places be sent: called once the signed-in user's downloads have loaded (useDownloadSync) */
  start: () => {
    ready = true
  },
  /** On sign out or a change of user, until the next user's downloads have loaded */
  stop: () => {
    ready = false
  },
  /** The places not yet on the server, by media id */
  pending: (): Record<string, PendingSpokenProgress> => downloadManager.getSpokenProgress(),
}
