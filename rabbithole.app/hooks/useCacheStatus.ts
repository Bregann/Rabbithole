import { cacheManager } from '@/cache/cacheManager'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { CacheStatus } from '@/interfaces/player/CacheStatus'
import { useCallback, useSyncExternalStore } from 'react'

/** Live download state of one song at the device's current quality */
export function useCacheStatus(songId: string): CacheStatus {
  const { quality } = useDeviceSettings()
  const getSnapshot = useCallback(() => cacheManager.getStatus(songId, quality), [songId, quality])

  return useSyncExternalStore(cacheManager.subscribe, getSnapshot, getSnapshot)
}
