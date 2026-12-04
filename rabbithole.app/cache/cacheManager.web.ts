import { createCacheStatusStore } from '@/cache/cacheStatusStore'
import { CacheManager, CacheRequest } from '@/interfaces/CacheManager'

const CACHE_NAME = 'rabbithole-audio-v1'
const MAX_ENTRIES = 40

const store = createCacheStatusStore()
const pending: { request: CacheRequest, key: string }[] = []
let working = false

// Cache Storage needs a secure context (https or localhost)
const isSupported = () => typeof window !== 'undefined' && 'caches' in window && window.isSecureContext

// Cache keys have to be http(s) URLs; this one never leaves the browser
const cacheUrl = (key: string) => `https://rabbithole.cache/${encodeURIComponent(key)}`

const trim = async (cache: Cache) => {
  const keys = await cache.keys()

  // Keys come back oldest first
  for (const request of keys.slice(0, Math.max(0, keys.length - MAX_ENTRIES))) {
    await cache.delete(request)
  }
}

const download = async ({ request, key }: { request: CacheRequest, key: string }) => {
  const cache = await caches.open(CACHE_NAME)

  if (await cache.match(cacheUrl(key))) {
    store.set(key, 'cached')
    return
  }

  store.set(key, 0)
  const response = await fetch(request.url, { credentials: 'include' })

  if (!response.ok || response.body === null) {
    throw new Error(`Download failed with ${response.status}`)
  }

  const total = Number(response.headers.get('Content-Length') ?? 0)
  const reader = response.body.getReader()
  const chunks: Uint8Array[] = []
  let received = 0
  let lastReported = 0

  for (;;) {
    const { done, value } = await reader.read()

    if (done) {
      break
    }

    chunks.push(value)
    received += value.length

    // Transcoded streams have no length; show them as downloading without a percentage
    const progress = total > 0 ? received / total : Number.NaN
    if (Number.isNaN(progress) || progress - lastReported >= 0.05) {
      lastReported = Number.isNaN(progress) ? 0 : progress
      store.set(key, progress)
    }
  }

  const contentType = response.headers.get('Content-Type') ?? 'audio/mpeg'
  await cache.put(cacheUrl(key), new Response(new Blob(chunks as BlobPart[], { type: contentType }), { headers: { 'Content-Type': contentType } }))
  store.set(key, 'cached')
  await trim(cache)
}

/** One download at a time, so the song that's playing keeps the bandwidth */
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
    if (!isSupported()) {
      return
    }

    for (const request of requests) {
      const key = store.key(request.songId, cacheKey)

      if (store.get(key) === 'stream' && !pending.some((job) => job.key === key)) {
        pending.push({ request, key })
      }
    }

    void work()
  },
  getPlayableUrl: async (songId, cacheKey) => {
    if (!isSupported()) {
      return null
    }

    const cache = await caches.open(CACHE_NAME)
    const match = await cache.match(cacheUrl(store.key(songId, cacheKey)))
    return match ? URL.createObjectURL(await match.blob()) : null
  },
  getStatus: (songId, cacheKey) => store.get(store.key(songId, cacheKey)),
  subscribe: store.subscribe,
  clear: async () => {
    pending.length = 0
    store.clear()

    if (isSupported()) {
      await caches.delete(CACHE_NAME)
    }
  },
}
