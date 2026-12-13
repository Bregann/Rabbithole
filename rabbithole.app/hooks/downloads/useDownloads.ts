import { downloadManager } from '@/downloads/downloadManager'
import { DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { useSyncExternalStore } from 'react'

/** Everything downloaded on this device, newest first, and the space it takes */
export function useDownloads(): { collections: DownloadedCollection[], totalBytes: number } {
  const collections = useSyncExternalStore(downloadManager.subscribe, downloadManager.getCollections, downloadManager.getCollections)
  const totalBytes = useSyncExternalStore(downloadManager.subscribe, downloadManager.getTotalBytes, downloadManager.getTotalBytes)
  return { collections, totalBytes }
}
