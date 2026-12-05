import { createCacheStatusStore } from '@/cache/cacheStatusStore'
import { mediaHeaders } from '@/helpers/api/mediaUrls'
import { CacheManager, CacheRequest } from '@/interfaces/CacheManager'
import * as FileSystem from 'expo-file-system/legacy'

const MAX_ENTRIES = 40
const directory = `${FileSystem.cacheDirectory}audio/`

const store = createCacheStatusStore()
const pending: { request: CacheRequest, key: string }[] = []
let working = false

const pathFor = (key: string) => `${directory}${key.replace(/[^a-zA-Z0-9-]/g, '_')}`

const trim = async () => {
  const names = await FileSystem.readDirectoryAsync(directory)

  if (names.length <= MAX_ENTRIES) {
    return
  }

  const files = await Promise.all(names.map(async (name) => {
    const info = await FileSystem.getInfoAsync(`${directory}${name}`)
    return { uri: `${directory}${name}`, modified: info.exists ? info.modificationTime : 0 }
  }))

  files.sort((a, b) => a.modified - b.modified)

  for (const file of files.slice(0, files.length - MAX_ENTRIES)) {
    await FileSystem.deleteAsync(file.uri, { idempotent: true })
  }
}

const download = async ({ request, key }: { request: CacheRequest, key: string }) => {
  const path = pathFor(key)

  if ((await FileSystem.getInfoAsync(path)).exists) {
    store.set(key, 'cached')
    return
  }

  await FileSystem.makeDirectoryAsync(directory, { intermediates: true }).catch(() => {})
  store.set(key, 0)

  // Download to a temporary name so a half-finished file is never played
  const temporaryPath = `${path}.part`
  const resumable = FileSystem.createDownloadResumable(request.url, temporaryPath, { headers: mediaHeaders() }, (progress) => {
    const { totalBytesWritten, totalBytesExpectedToWrite } = progress
    store.set(key, totalBytesExpectedToWrite > 0 ? totalBytesWritten / totalBytesExpectedToWrite : Number.NaN)
  })
  const result = await resumable.downloadAsync()

  if (result === undefined || result.status !== 200) {
    await FileSystem.deleteAsync(temporaryPath, { idempotent: true })
    throw new Error('Download failed')
  }

  await FileSystem.moveAsync({ from: temporaryPath, to: path })
  store.set(key, 'cached')
  await trim()
}

const work = async () => {
  if (working) {
    return
  }

  working = true

  while (pending.length > 0) {
    const job = pending.shift()!

    try {
      await download(job)
    } catch {
      store.set(job.key, 'stream')
    }
  }

  working = false
}

export const cacheManager: CacheManager = {
  prefetch: (requests, cacheKey) => {
    for (const request of requests) {
      const key = store.key(request.songId, cacheKey)

      if (store.get(key) === 'stream' && !pending.some((job) => job.key === key)) {
        pending.push({ request, key })
      }
    }

    void work()
  },
  getPlayableUrl: async (songId, cacheKey) => {
    const path = pathFor(store.key(songId, cacheKey))
    return (await FileSystem.getInfoAsync(path)).exists ? path : null
  },
  getStatus: (songId, cacheKey) => store.get(store.key(songId, cacheKey)),
  subscribe: store.subscribe,
  clear: async () => {
    pending.length = 0
    store.clear()
    await FileSystem.deleteAsync(directory, { idempotent: true })
  },
}
