import { downloadManager } from '@/downloads/downloadManager'
import { DownloadedCollection } from '@/interfaces/downloads/DownloadedCollection'
import { useSyncExternalStore } from 'react'

/**
 * Everything downloaded on this device, newest first, the space it takes, and whether the saved index has been read yet
 * (until then the list is empty whatever is downloaded)
 */
export function useDownloads(): { collections: DownloadedCollection[], totalBytes: number, isLoaded: boolean } {
  const collections = useSyncExternalStore(downloadManager.subscribe, downloadManager.getCollections, downloadManager.getCollections)
  const totalBytes = useSyncExternalStore(downloadManager.subscribe, downloadManager.getTotalBytes, downloadManager.getTotalBytes)
  const isLoaded = useSyncExternalStore(downloadManager.subscribe, downloadManager.isLoaded, downloadManager.isLoaded)
  return { collections, totalBytes, isLoaded }
}
