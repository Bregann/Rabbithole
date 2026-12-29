import { authApiClient } from '@/helpers/api/apiClient'
import { queueStorage } from '@/helpers/queue'
import { GetSongLevelsDto } from '@/interfaces/api/player/GetSongLevelsDto'
import { GetSongLevelsRequest } from '@/interfaces/api/player/GetSongLevelsRequest'

/**
 * How loud songs are, from the server, for volume levelling. Kept on the device so downloads are levelled with no
 * connection. The server measures a song the first time it's asked about, which takes it a few seconds, so songs coming up
 * are asked for early and again until they're known. Like the queue keeper that's driven by the player's progress:
 * Android freezes the app's timers off the screen.
 */

const STORED_AS = 'levels'
const MAX_STORED = 5000
/** As many as the server takes at once */
const BATCH_SIZE = 100
const FIRST_RETRY_MS = 5_000
const LAST_RETRY_MS = 60_000

let levels = new Map<string, number | null>()
/** Songs the server has answered for since the app started: a stored level may be from before the file was replaced */
const confirmed = new Set<string>()
const listeners = new Set<() => void>()
let loading: Promise<void> | null = null
let wanted: string[] = []
let asking = false
let retryMs = FIRST_RETRY_MS
let retryAt = 0

const load = () => {
  loading ??= queueStorage.read(STORED_AS).then((json) => {
    const stored: [string, number | null][] = json === null ? [] : JSON.parse(json)
    levels = new Map([...stored, ...levels])
    listeners.forEach((listener) => listener())
  }).catch(() => {})
  return loading
}

const fetchLevels = async (request: GetSongLevelsRequest) => {
  const response = await authApiClient.post<GetSongLevelsDto>('/api/Player/GetSongLevels', request)

  if (response.status !== 200) {
    return
  }

  for (const { songId, loudnessLufs } of response.data.levels) {
    confirmed.add(songId)
    // Taken out first so the ones stored are the ones played last
    levels.delete(songId)
    levels.set(songId, loudnessLufs)
  }

  if (response.data.levels.length > 0) {
    listeners.forEach((listener) => listener())
    await queueStorage.write(STORED_AS, JSON.stringify([...levels].slice(-MAX_STORED)))
  }
}

const askForWanted = async () => {
  const missing = wanted.filter((songId) => !confirmed.has(songId))

  if (missing.length === 0 || asking) {
    return
  }

  asking = true

  try {
    await fetchLevels({ songIds: missing.slice(0, BATCH_SIZE), measureMissing: true })
  } catch {
    // No connection: asked for again below
  } finally {
    asking = false
    retryAt = Date.now() + retryMs
    retryMs = Math.min(LAST_RETRY_MS, retryMs * 2)
  }
}

export const songLevels = {
  /** LUFS. Null when it can't be measured, undefined when it isn't known yet */
  get: (songId: string) => levels.get(songId),

  subscribe: (listener: () => void) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },

  /** The songs playing now and next: asks for the ones that aren't known */
  want: async (songIds: string[]) => {
    await load()
    const isNew = songIds.some((songId) => !wanted.includes(songId))
    wanted = songIds

    if (isNew) {
      retryMs = FIRST_RETRY_MS
      await askForWanted()
    }
  },

  /** Called with every progress update: asks again now and then for songs that weren't known */
  progressed: () => {
    if (Date.now() >= retryAt) {
      void askForWanted()
    }
  },

  /** Fetches whatever the server already knows about these (downloads), so they're levelled offline too */
  fetchKnown: async (songIds: string[]) => {
    await load()
    const missing = songIds.filter((songId) => !levels.has(songId))

    for (let i = 0; i < missing.length; i += BATCH_SIZE) {
      await fetchLevels({ songIds: missing.slice(i, i + BATCH_SIZE), measureMissing: false })
    }
  },
}
