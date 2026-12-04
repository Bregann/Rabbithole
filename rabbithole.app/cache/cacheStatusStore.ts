import { CacheStatus } from '@/interfaces/player/CacheStatus'

/** Download progress shared by both cache managers, keyed by quality and song */
export const createCacheStatusStore = () => {
  const statuses = new Map<string, CacheStatus>()
  const listeners = new Set<() => void>()

  return {
    key: (songId: string, cacheKey: string) => `${cacheKey}-${songId}`,
    get: (key: string): CacheStatus => statuses.get(key) ?? 'stream',
    set: (key: string, status: CacheStatus) => {
      if (status === 'stream') {
        statuses.delete(key)
      } else {
        statuses.set(key, status)
      }

      listeners.forEach((listener) => listener())
    },
    clear: () => {
      statuses.clear()
      listeners.forEach((listener) => listener())
    },
    subscribe: (listener: () => void) => {
      listeners.add(listener)
      return () => {
        listeners.delete(listener)
      }
    },
  }
}
