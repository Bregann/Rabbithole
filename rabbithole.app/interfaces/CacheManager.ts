import { CacheStatus } from '@/interfaces/player/CacheStatus'

export interface CacheRequest {
  songId: string
  url: string
}

/**
 * Downloads the next few songs ahead of time so playback survives a bad connection. Implemented by
 * cache/cacheManager.web.ts (Cache Storage) and cache/cacheManager.native.ts (expo-file-system).
 * Keys include the quality, so changing quality never plays a stale file.
 */
export interface CacheManager {
  /** Starts downloads for any of these that aren't cached or already downloading */
  prefetch: (_requests: CacheRequest[], _cacheKey: string) => void
  /** A local URL for a cached song, or null to stream it. The same song gives the same URL while it's in use */
  getPlayableUrl: (_songId: string, _cacheKey: string) => Promise<string | null>
  getStatus: (_songId: string, _cacheKey: string) => CacheStatus
  subscribe: (_listener: () => void) => () => void
  clear: () => Promise<void>
}
