import { downloadManager } from '@/downloads/downloadManager'
import { useCallback, useSyncExternalStore } from 'react'

/** The cover's local URL when it's been downloaded (so it shows offline), else null to load it from the server */
export function useDownloadedCover(coverArtId: string | null): string | null {
  const getSnapshot = useCallback(() => (coverArtId === null ? null : downloadManager.coverUrl(coverArtId)), [coverArtId])
  return useSyncExternalStore(downloadManager.subscribe, getSnapshot, getSnapshot)
}
