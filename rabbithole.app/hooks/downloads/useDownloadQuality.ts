import { downloadManager } from '@/downloads/downloadManager'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { useSyncExternalStore } from 'react'

/** The quality new downloads are made at. It's kept with the downloads, not the other playback settings */
export function useDownloadQuality(): StreamQuality {
  return useSyncExternalStore(downloadManager.subscribe, downloadManager.getQuality, downloadManager.getQuality)
}
