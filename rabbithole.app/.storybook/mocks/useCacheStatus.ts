import type { CacheStatus } from '@/interfaces/player/CacheStatus'
import { useWorld } from '../world/world'

// Stands in for '@/hooks/player/useCacheStatus'
export function useCacheStatus(songId: string): CacheStatus {
  return useWorld().cache[songId] ?? 'stream'
}
