import { DownloadStorage } from '@/interfaces/downloads/DownloadStorage'

const CACHE_NAME = 'rabbithole-downloads-v1'
const INDEX_NAME = 'index.json'
// Audio blob URLs hold the whole song in memory: keep enough for the songs the player holds and revoke the oldest.
// Covers are small and shown everywhere, so theirs are kept
const MAX_AUDIO_URLS = 8

const objectUrls = new Map<string, string>()
let askedToPersist = false

// Cache Storage needs a secure context (https or localhost)
const isSupported = () => typeof window !== 'undefined' && 'caches' in window && window.isSecureContext

// Cache keys have to be http(s) URLs; these never leave the browser
const keyFor = (name: string) => `https://rabbithole.downloads/${encodeURIComponent(name)}`
const nameOf = (key: string) => decodeURIComponent(new URL(key).pathname.slice(1))

const isAudio = (name: string) => !name.startsWith('cover-')

const openCache = () => caches.open(CACHE_NAME)

const revoke = (name: string) => {
  const url = objectUrls.get(name)

  if (url !== undefined) {
    URL.revokeObjectURL(url)
    objectUrls.delete(name)
  }
}

/** Reads a response's body, reporting how far through it is (NaN when the length isn't known, as for transcodes) */
const readWithProgress = async (response: Response, onProgress: (_fraction: number) => void): Promise<Blob> => {
  const total = Number(response.headers.get('Content-Length') ?? 0)
  const reader = response.body!.getReader()
  const chunks: Uint8Array[] = []
  let received = 0

  for (;;) {
    const { done, value } = await reader.read()

    if (done) {
      break
    }

    chunks.push(value)
    received += value.length
    onProgress(total > 0 ? received / total : Number.NaN)
  }

  return new Blob(chunks as BlobPart[], { type: response.headers.get('Content-Type') ?? 'application/octet-stream' })
}

export const downloadStorage: DownloadStorage = {
  isSupported,
  readIndex: async () => {
    const match = await (await openCache()).match(keyFor(INDEX_NAME))
    return match ? match.text() : null
  },
  writeIndex: async (json) => {
    await (await openCache()).put(keyFor(INDEX_NAME), new Response(json, { headers: { 'Content-Type': 'application/json' } }))
  },
  saveFile: async (name, url, onProgress) => {
    // Without this the browser may clear downloads when it runs short of space
    if (!askedToPersist) {
      askedToPersist = true
      await navigator.storage?.persist?.().catch(() => false)
    }

    // Past the HTTP cache: the copy an <img> left there was fetched without CORS, so this request would be refused
    const response = await fetch(url, { credentials: 'include', cache: 'no-store' })

    if (!response.ok || response.body === null) {
      return { status: response.status, bytes: 0 }
    }

    const blob = await readWithProgress(response, onProgress)
    await (await openCache()).put(keyFor(name), new Response(blob, { headers: { 'Content-Type': blob.type } }))
    return { status: 200, bytes: blob.size }
  },
  fileUrl: async (name) => {
    const existing = objectUrls.get(name)

    if (existing !== undefined) {
      // Most recently used last
      objectUrls.delete(name)
      objectUrls.set(name, existing)
      return existing
    }

    const match = await (await openCache()).match(keyFor(name))

    if (!match) {
      return null
    }

    const url = URL.createObjectURL(await match.blob())
    objectUrls.set(name, url)

    const audioNames = [...objectUrls.keys()].filter(isAudio)
    audioNames.slice(0, Math.max(0, audioNames.length - MAX_AUDIO_URLS)).forEach(revoke)

    return url
  },
  deleteFile: async (name) => {
    revoke(name)
    await (await openCache()).delete(keyFor(name))
  },
  listFiles: async () => {
    if (!isSupported()) {
      return []
    }

    const keys = await (await openCache()).keys()
    return keys.map((request) => nameOf(request.url)).filter((name) => name !== INDEX_NAME)
  },
  deleteAll: async () => {
    objectUrls.forEach((url) => URL.revokeObjectURL(url))
    objectUrls.clear()
    await caches.delete(CACHE_NAME)
  },
  freeBytes: async () => {
    const estimate = await navigator.storage?.estimate?.().catch(() => null)
    return estimate?.quota !== undefined && estimate.usage !== undefined ? estimate.quota - estimate.usage : null
  },
}
