import { downloadManager } from '@/downloads/downloadManager'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import { DownloadKind } from '@/interfaces/downloads/DownloadedCollection'
import { useCallback, useSyncExternalStore } from 'react'

/** How far an album's, playlist's or the liked songs' download has got, kept up to date */
export function useDownloadStatus(kind: DownloadKind, id: string): CollectionDownloadStatus {
  const getSnapshot = useCallback(() => downloadManager.getStatus(kind, id), [kind, id])
  return useSyncExternalStore(downloadManager.subscribe, getSnapshot, getSnapshot)
}
