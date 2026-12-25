import { authApiClient } from '@/helpers/api/apiClient'
import { queueStorage } from '@/helpers/queue'
import { QueueSnapshot, SavedQueue } from '@/interfaces/player/SavedQueue'
import { savedQueueSlice, saveQueueRequest } from '@/player/savedQueue'

/**
 * Keeps the queue safe while it plays: on this device, so closing the app (or having no connection) never loses it, and
 * in Navidrome, so it follows the user to the car and their other devices.
 *
 * Android freezes the app's timers once it's off the screen, so nothing here relies on one: while the app is in the
 * background every change is saved at once, and the player's progress (which keeps arriving) does the regular saves.
 * Saves reach the server one at a time, so a slow one can't land after a newer one and bring the old queue back.
 */

/** Skipping through songs saves once, at the end */
const SEND_DELAY_MS = 2_000
/** How often the place in the song is kept on the device while it plays */
const KEEP_EVERY_MS = 5_000
/** How often it's sent to the server */
const SEND_EVERY_MS = 60_000

/** The songs are written only when they change: a long queue is too big to write out every few seconds */
interface StoredSongs extends QueueSnapshot {
  id: string
  username: string
  changedAt: number
}

/** Where the listener is in those songs, written often */
interface StoredPlace {
  id: string
  index: number
  positionSeconds: number
  changedAt: number
  isOnServer: boolean
}

interface KeptQueue {
  id: string
  username: string
  snapshot: QueueSnapshot
  changedAt: number
}

let current: KeptQueue | null = null
// Every change counts up, so it's known whether the server has the latest
let version = 0
let sentVersion = 0
let keptAt = 0
let triedAt = 0
let sendDueAt: number | null = null
let sendTimer: ReturnType<typeof setTimeout> | undefined
let sending: Promise<void> | null = null
let sendAgain = false
let writes: Promise<void> = Promise.resolve()

/** One write at a time, in order. A failed one (storage full) is made up for by the next, and by the server's copy */
const write = (task: () => Promise<void>) => {
  writes = writes.then(task).catch(() => {})
  return writes
}

const writeSongs = ({ id, username, snapshot, changedAt }: KeptQueue) => {
  const stored: StoredSongs = { id, username, changedAt, ...snapshot }
  return write(() => queueStorage.write('songs', JSON.stringify(stored)))
}

const writePlace = ({ id, snapshot, changedAt }: KeptQueue) => {
  keptAt = Date.now()
  const place: StoredPlace = {
    id, index: snapshot.index, positionSeconds: snapshot.positionSeconds, changedAt, isOnServer: sentVersion === version,
  }
  return write(() => queueStorage.write('place', JSON.stringify(place)))
}

const cancelDelayedSend = () => {
  clearTimeout(sendTimer)
  sendDueAt = null
}

const sendUntilDone = async () => {
  do {
    sendAgain = false
    const sent = current
    const sentAs = version

    if (sent === null || sentAs === sentVersion) {
      return
    }

    triedAt = Date.now()
    await authApiClient.post('/api/Player/SavePlayQueue', saveQueueRequest(sent.snapshot))

    // Forgotten or signed out while it was on its way: it isn't this queue's save any more
    if (current?.id === sent.id) {
      sentVersion = sentAs
      current = { ...current, changedAt: Date.now() }
      void writePlace(current)
    }
  } while (sendAgain)
}

/** Sends the latest to the server; one already on its way is followed by the latest. Rejects when it can't be sent */
const send = (): Promise<void> => {
  cancelDelayedSend()

  if (sending !== null) {
    sendAgain = true
    return sending
  }

  sending = sendUntilDone().finally(() => {
    sending = null
  })
  return sending
}

/** Not sent now, it goes with a later one: the next change, or in a while if it's still playing */
const trySend = () => {
  send().catch(() => {})
}

const parse = <T>(json: string | null): T | null => {
  try {
    return json === null ? null : JSON.parse(json) as T
  } catch {
    return null
  }
}

export const queueKeeper = {
  /** The queue, the song or what's playing changed. Urgent saves it on the server now, not in a moment */
  changed: (username: string, snapshot: QueueSnapshot, urgent: boolean) => {
    const slice = savedQueueSlice(snapshot.songs, snapshot.index)
    const previous = current
    const sameSongs = previous !== null && previous.username === username && previous.snapshot.source === snapshot.source
      && previous.snapshot.songs.length === slice.songs.length && previous.snapshot.songs.every((song, i) => song === slice.songs[i])
    const changedAt = Date.now()
    const id = sameSongs ? previous.id : `${changedAt}-${version}`

    version += 1
    current = { id, username, snapshot: { ...snapshot, ...slice }, changedAt }

    if (!sameSongs) {
      void writeSongs(current)
    }

    void writePlace(current)
    cancelDelayedSend()

    if (urgent) {
      trySend()
      return
    }

    sendDueAt = changedAt + SEND_DELAY_MS
    sendTimer = setTimeout(trySend, SEND_DELAY_MS)
  },

  /** The song has played on. Called with every progress update; saves now and then */
  progressed: (positionSeconds: number) => {
    if (current === null) {
      return
    }

    const now = Date.now()

    if (Math.floor(positionSeconds) !== Math.floor(current.snapshot.positionSeconds)) {
      version += 1
      current = { ...current, snapshot: { ...current.snapshot, positionSeconds }, changedAt: now }
    }

    if (sentVersion === version) {
      return
    }

    if (now - keptAt >= KEEP_EVERY_MS) {
      void writePlace(current)
    }

    // The timer for a change made just before the screen went off never comes, so this stands in for it
    if ((sendDueAt !== null && now >= sendDueAt) || (sendDueAt === null && now - triedAt >= SEND_EVERY_MS)) {
      trySend()
    }
  },

  /** Saves where it's got to, before the app may be closed */
  flush: () => {
    if (current !== null && sentVersion !== version) {
      void writePlace(current)
      trySend()
    }
  },

  /** Saves the queue on the server and waits for it, e.g. before another device carries on from it */
  saveNow: async (username: string, snapshot: QueueSnapshot) => {
    queueKeeper.changed(username, snapshot, false)
    await send()
  },

  /** Another device's queue is taking over here: nothing of the old one may be saved after it */
  forget: () => {
    cancelDelayedSend()
    sendAgain = false
    current = null
  },

  /** This device's copy of the user's queue. No songs means they emptied it here; null means there's no copy */
  load: async (username: string): Promise<SavedQueue | null> => {
    await writes
    const songs = parse<StoredSongs>(await queueStorage.read('songs'))
    const place = parse<StoredPlace>(await queueStorage.read('place'))

    if (songs === null || songs.username !== username) {
      return null
    }

    // The app was closed between writing the songs and the place in them: the songs say where they started
    const { index, positionSeconds, changedAt } = place?.id === songs.id ? place : songs
    const isOnServer = place?.id === songs.id && place.isOnServer
    return { songs: songs.songs, source: songs.source, index, positionSeconds, changedAt, isOnServer }
  },

  /** On sign out, so the next person to sign in finds nothing of it */
  clear: () => {
    queueKeeper.forget()
    return write(async () => {
      await queueStorage.remove('songs')
      await queueStorage.remove('place')
    })
  },
}
