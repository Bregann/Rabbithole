import { cacheManager } from '@/cache/cacheManager'
import { downloadManager } from '@/downloads/downloadManager'
import { CacheManager } from '@/interfaces/CacheManager'

/**
 * The songs the player can play from the device: downloads first (any quality, kept until removed), then the cache of
 * upcoming songs. The player and the queue's labels use this, so a downloaded song is never cached again.
 * Clearing it only clears the cache: downloads are removed from Settings or their own pages.
 */
export const localAudio: CacheManager = {
  prefetch: (requests, cacheKey) => cacheManager.prefetch(requests.filter((request) => !downloadManager.isDownloaded(request.songId)), cacheKey),
  getPlayableUrl: async (songId, cacheKey) => (await downloadManager.getPlayableUrl(songId)) ?? cacheManager.getPlayableUrl(songId, cacheKey),
  getStatus: (songId, cacheKey) => (downloadManager.isDownloaded(songId) ? 'downloaded' : cacheManager.getStatus(songId, cacheKey)),
  subscribe: (listener) => {
    const stopCache = cacheManager.subscribe(listener)
    const stopDownloads = downloadManager.subscribe(listener)

    return () => {
      stopCache()
      stopDownloads()
    }
  },
  clear: cacheManager.clear,
}
