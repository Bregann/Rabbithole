import type { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import type { DownloadKind } from '@/interfaces/downloads/DownloadedCollection'
import { useWorld } from '../world/world'

// Stands in for '@/hooks/downloads/useDownloadedCover', 'useDownloadStatus' and 'useDownloadSync': nothing is stored
export function useDownloadedCover(_coverArtId: string | null): string | null {
  return null
}

export function useDownloadStatus(_kind: DownloadKind, _id: string): CollectionDownloadStatus {
  return useWorld().download
}

export function useDownloadSync(_username: string): void {}
