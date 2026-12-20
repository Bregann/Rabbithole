import { authApiClient } from '@/helpers/api/apiClient'
import { coverArtUrl, streamUrl } from '@/helpers/api/mediaUrls'
import { downloadStorage as storage } from '@/helpers/downloads'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import { DownloadedCollection, DownloadKind } from '@/interfaces/downloads/DownloadedCollection'
import { DownloadedFile } from '@/interfaces/downloads/DownloadedFile'
import { SavedFile } from '@/interfaces/downloads/DownloadStorage'
import { PendingSpokenProgress } from '@/interfaces/downloads/PendingSpokenProgress'
import { downloadedCoverArtId, downloadedSongs, isSameDownload } from './downloadedCollections'

/**
 * Albums, playlists and liked songs kept on the device to play without a connection. Each song is saved once however
 * many downloads it's in, and goes when the last of them is removed. Covers are saved too, so pages and the lock screen
 * have art offline. One download at a time, songs in the order they were asked for, and anything that fails (usually
 * no connection) is tried again on the next sync. The player finds downloaded songs through cache/localAudio.
 */

const INDEX_VERSION = 1
// Saving the index after every song would rewrite it hundreds of times for a long playlist
const SAVE_DELAY_MS = 2000
const COVER_SIZE = 600

interface DownloadIndex {
  version: number
  /** Whose downloads these are: someone else signing in on this device starts with none */
  username: string | null
  quality: StreamQuality
  collections: DownloadedCollection[]
  songs: Record<string, DownloadedFile>
  covers: Record<string, DownloadedFile>
  /** Places in episodes and audiobook parts that haven't reached the server yet, by media id (downloads/spokenProgressQueue) */
  spokenProgress: Record<string, PendingSpokenProgress>
}

interface Job {
  kind: 'song' | 'cover'
  id: string
}

const NOT_DOWNLOADED: CollectionDownloadStatus = { state: 'none', downloadedSongs: 0, totalSongs: 0, bytes: 0 }

const emptyIndex = (): DownloadIndex => ({ version: INDEX_VERSION, username: null, quality: 'High', collections: [], songs: {}, covers: {}, spokenProgress: {} })

let index = emptyIndex()
let loadPromise: Promise<void> | null = null
let isLoaded = false
let saveTimer: ReturnType<typeof setTimeout> | null = null
let queue: Job[] = []
let working = false
const failedSongs = new Set<string>()
const failedCovers = new Set<string>()
const coverUrls = new Map<string, string>()
const listeners = new Set<() => void>()
let statusMemo = new Map<string, CollectionDownloadStatus>()
let totalBytesMemo: number | null = null

const safeName = (id: string) => id.replace(/[^a-zA-Z0-9_-]/g, '_')
const songFile = (songId: string) => `song-${safeName(songId)}`
const coverFile = (coverArtId: string) => `cover-${safeName(coverArtId)}`

const without = (files: Record<string, DownloadedFile>, ids: string[]) =>
  Object.fromEntries(Object.entries(files).filter(([id]) => !ids.includes(id)))

const emit = () => {
  statusMemo = new Map()
  totalBytesMemo = null
  listeners.forEach((listener) => listener())
}

const save = () => storage.writeIndex(JSON.stringify(index)).catch(() => {})

const scheduleSave = () => {
  if (saveTimer === null) {
    saveTimer = setTimeout(() => {
      saveTimer = null
      void save()
    }, SAVE_DELAY_MS)
  }
}

const saveNow = async () => {
  if (saveTimer !== null) {
    clearTimeout(saveTimer)
    saveTimer = null
  }

  await save()
}

const wantedSongs = () => new Set(index.collections.flatMap((collection) => downloadedSongs(collection).map((song) => song.id)))

const wantedCovers = () => {
  const covers = new Set<string>()

  for (const collection of index.collections) {
    const coverArtId = downloadedCoverArtId(collection)

    if (coverArtId !== null) {
      covers.add(coverArtId)
    }

    downloadedSongs(collection).forEach((song) => song.coverArtId !== null && covers.add(song.coverArtId))
  }

  return covers
}

/** A download that got 401 because the access token ran out during a long run: any API call refreshes it */
const saveSignedIn = async (name: string, url: string): Promise<SavedFile> => {
  const first = await storage.saveFile(name, url, () => {})

  if (first.status !== 401) {
    return first
  }

  await authApiClient.get('/api/Auth/GetCurrentUser').catch(() => {})
  return storage.saveFile(name, url, () => {})
}

const downloadCover = async (coverArtId: string) => {
  const result = await saveSignedIn(coverFile(coverArtId), coverArtUrl(coverArtId, COVER_SIZE))

  if (result.status !== 200) {
    failedCovers.add(coverArtId)
    return
  }

  // Removed while it downloaded
  if (!wantedCovers().has(coverArtId)) {
    await storage.deleteFile(coverFile(coverArtId))
    return
  }

  index = { ...index, covers: { ...index.covers, [coverArtId]: { bytes: result.bytes } } }
  const url = await storage.fileUrl(coverFile(coverArtId))

  if (url !== null) {
    coverUrls.set(coverArtId, url)
  }
}

const downloadSong = async (songId: string) => {
  const quality = index.quality
  const result = await saveSignedIn(songFile(songId), streamUrl(songId, quality))

  if (result.status !== 200) {
    failedSongs.add(songId)
    return
  }

  if (!wantedSongs().has(songId)) {
    await storage.deleteFile(songFile(songId))
    return
  }

  index = { ...index, songs: { ...index.songs, [songId]: { bytes: result.bytes, quality } } }
}

const work = async () => {
  if (working) {
    return
  }

  working = true

  while (queue.length > 0) {
    const job = queue.shift()!

    try {
      await (job.kind === 'cover' ? downloadCover(job.id) : downloadSong(job.id))
    } catch {
      // No connection: tried again on the next sync
      (job.kind === 'cover' ? failedCovers : failedSongs).add(job.id)
    }

    scheduleSave()
    emit()
  }

  working = false
  await saveNow()
}

/** Queues whatever the downloads need that isn't saved yet: covers first, they're small and every page shows them */
const queueMissing = () => {
  const queued = new Set(queue.map((job) => `${job.kind}:${job.id}`))

  for (const coverArtId of wantedCovers()) {
    if (index.covers[coverArtId] === undefined && !failedCovers.has(coverArtId) && !queued.has(`cover:${coverArtId}`)) {
      queue.push({ kind: 'cover', id: coverArtId })
    }
  }

  for (const songId of wantedSongs()) {
    if (index.songs[songId] === undefined && !failedSongs.has(songId) && !queued.has(`song:${songId}`)) {
      queue.push({ kind: 'song', id: songId })
    }
  }

  emit()
  void work()
}

/** Deletes the songs and covers no download needs any more, and stops any still queued */
const removeUnwanted = async () => {
  const songs = wantedSongs()
  const covers = wantedCovers()
  queue = queue.filter((job) => (job.kind === 'song' ? songs.has(job.id) : covers.has(job.id)))

  const goneSongs = Object.keys(index.songs).filter((id) => !songs.has(id))
  const goneCovers = Object.keys(index.covers).filter((id) => !covers.has(id))

  if (goneSongs.length === 0 && goneCovers.length === 0) {
    return
  }

  index = { ...index, songs: without(index.songs, goneSongs), covers: without(index.covers, goneCovers) }
  goneCovers.forEach((id) => coverUrls.delete(id))
  await Promise.all([
    ...goneSongs.map((id) => storage.deleteFile(songFile(id)).catch(() => {})),
    ...goneCovers.map((id) => storage.deleteFile(coverFile(id)).catch(() => {})),
  ])
}

/** Puts the collection in the index (or replaces what was there) and downloads what's new */
const store = async (collection: DownloadedCollection) => {
  const existing = index.collections.find((candidate) => isSameDownload(candidate, collection.kind, collection.id))
  const next = { ...collection, addedAt: existing?.addedAt ?? collection.addedAt } as DownloadedCollection

  if (existing !== undefined && JSON.stringify(existing) === JSON.stringify(next)) {
    return
  }

  index = {
    ...index,
    collections: existing !== undefined
      ? index.collections.map((candidate) => (candidate === existing ? next : candidate))
      : [next, ...index.collections],
  }

  await removeUnwanted()
  await saveNow()
  queueMissing()
}

const clearEverything = async () => {
  queue = []
  failedSongs.clear()
  failedCovers.clear()
  coverUrls.clear()
  index = { ...emptyIndex(), username: index.username, quality: index.quality }
  await storage.deleteAll().catch(() => {})
}

const load = (): Promise<void> => {
  loadPromise ??= (async () => {
    if (!storage.isSupported()) {
      isLoaded = true
      emit()
      return
    }

    try {
      const json = await storage.readIndex()
      const saved = json === null ? null : JSON.parse(json) as Partial<DownloadIndex>

      if (saved?.version === INDEX_VERSION) {
        index = { ...emptyIndex(), ...saved }
      }
    } catch {
      // A damaged index starts over; its files are cleared out below
    }

    // Files nothing points at (half-finished downloads, removals cut short) go; songs whose file has gone download again
    const files = await storage.listFiles()
    const present = new Set(files)
    const known = new Set([...Object.keys(index.songs).map(songFile), ...Object.keys(index.covers).map(coverFile)])
    await Promise.all(files.filter((name) => !known.has(name)).map((name) => storage.deleteFile(name).catch(() => {})))
    index = {
      ...index,
      songs: Object.fromEntries(Object.entries(index.songs).filter(([id]) => present.has(songFile(id)))),
      covers: Object.fromEntries(Object.entries(index.covers).filter(([id]) => present.has(coverFile(id)))),
    }

    await Promise.all(Object.keys(index.covers).map(async (id) => {
      const url = await storage.fileUrl(coverFile(id))

      if (url !== null) {
        coverUrls.set(id, url)
      }
    }))

    isLoaded = true
    emit()
    queueMissing()
  })()

  return loadPromise
}

export const downloadManager = {
  isSupported: (): boolean => storage.isSupported(),
  /** Reads what's downloaded and carries on with anything unfinished. Safe to call more than once */
  load,
  isLoaded: () => isLoaded,
  subscribe: (listener: () => void) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },

  /** Newest first. The same array until something changes, for useSyncExternalStore */
  getCollections: (): DownloadedCollection[] => index.collections,
  getCollection: (kind: DownloadKind, id: string): DownloadedCollection | null =>
    index.collections.find((collection) => isSameDownload(collection, kind, id)) ?? null,
  /** The same object until something changes, for useSyncExternalStore */
  getStatus: (kind: DownloadKind, id: string): CollectionDownloadStatus => {
    const key = `${kind}:${id}`
    const memo = statusMemo.get(key)

    if (memo !== undefined) {
      return memo
    }

    const collection = index.collections.find((candidate) => isSameDownload(candidate, kind, id))
    let status = NOT_DOWNLOADED

    if (collection !== undefined) {
      const songIds = [...new Set(downloadedSongs(collection).map((song) => song.id))]
      const downloaded = songIds.filter((songId) => index.songs[songId] !== undefined)
      const failed = songIds.filter((songId) => index.songs[songId] === undefined && failedSongs.has(songId))
      const state = downloaded.length === songIds.length
        ? 'downloaded'
        : downloaded.length + failed.length === songIds.length ? 'incomplete' : 'downloading'

      status = {
        state,
        downloadedSongs: downloaded.length,
        totalSongs: songIds.length,
        bytes: downloaded.reduce((total, songId) => total + index.songs[songId].bytes, 0),
      }
    }

    statusMemo.set(key, status)
    return status
  },
  /** Everything downloads take: songs and covers */
  getTotalBytes: (): number => {
    totalBytesMemo ??= [...Object.values(index.songs), ...Object.values(index.covers)].reduce((total, file) => total + file.bytes, 0)
    return totalBytesMemo
  },
  freeBytes: () => storage.freeBytes(),
  hasFailures: () => failedSongs.size > 0 || failedCovers.size > 0,

  isDownloaded: (songId: string): boolean => index.songs[songId] !== undefined,
  /** The downloaded file for the player, or null to use the cache or stream */
  getPlayableUrl: async (songId: string): Promise<string | null> => {
    await load()
    return index.songs[songId] !== undefined ? storage.fileUrl(songFile(songId)) : null
  },
  /** A downloaded cover's local URL, or null to load it from the server */
  coverUrl: (coverArtId: string): string | null => coverUrls.get(coverArtId) ?? null,

  getQuality: (): StreamQuality => index.quality,
  /** Songs already downloaded keep the quality they were downloaded at */
  setQuality: async (quality: StreamQuality) => {
    await load()
    index = { ...index, quality }
    await saveNow()
    emit()
  },

  /** Downloads a collection, or replaces a downloaded one's songs with these */
  download: async (collection: DownloadedCollection) => {
    await load()
    await store(collection)
  },
  /** Fresh data for a collection: replaces it if it's downloaded (songs added download, songs removed go) */
  refresh: async (collection: DownloadedCollection) => {
    await load()

    if (index.collections.some((candidate) => isSameDownload(candidate, collection.kind, collection.id))) {
      await store(collection)
    }
  },
  remove: async (kind: DownloadKind, id: string) => {
    await load()
    index = { ...index, collections: index.collections.filter((collection) => !isSameDownload(collection, kind, id)) }
    await removeUnwanted()
    await saveNow()
    emit()
  },
  /**
   * Places in episodes and audiobook parts not yet sent to the server. Kept with the downloads so they survive a restart
   * and go with them when someone else signs in
   */
  getSpokenProgress: (): Record<string, PendingSpokenProgress> => index.spokenProgress,
  /** Changes them from what's there once the index has loaded, so two changes at once can't undo each other */
  updateSpokenProgress: async (update: (_current: Record<string, PendingSpokenProgress>) => Record<string, PendingSpokenProgress>) => {
    await load()
    index = { ...index, spokenProgress: update(index.spokenProgress) }
    await saveNow()
  },
  removeAll: async () => {
    await load()
    // Places not yet sent aren't downloads: they still go to the server
    const spokenProgress = index.spokenProgress
    await clearEverything()
    index = { ...index, spokenProgress }
    await saveNow()
    emit()
  },
  /** Tries the songs and covers that failed again, e.g. once the connection is back */
  retry: async () => {
    await load()
    failedSongs.clear()
    failedCovers.clear()
    queueMissing()
  },
  /** The signed-in user. Downloads belong to whoever made them, so another user's are removed */
  setUser: async (username: string) => {
    await load()

    if (index.username === username) {
      return
    }

    if (index.username !== null) {
      await clearEverything()
    }

    index = { ...index, username }
    await saveNow()
    emit()
  },
}
