import { StatusTone } from '@/helpers/ui/requestHelper'
import { YouTubeDownloadStatus } from '@/interfaces/api/enums/YouTubeDownloadStatus'
import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'

const youTubeLink = /^https?:\/\/(www\.|m\.|music\.)?(youtube\.com|youtu\.be)\/\S+$/i

/** Worth sending to the server: the server does the real check */
export const looksLikeYouTubeLink = (text: string): boolean => youTubeLink.test(text.trim())

const statusLabels: Record<YouTubeDownloadStatus, string> = {
  Queued: 'WAITING',
  Downloading: 'DOWNLOADING',
  Done: 'SAVED',
  Failed: 'FAILED',
}

const statusTones: Record<YouTubeDownloadStatus, StatusTone> = {
  Queued: 'neutral',
  Downloading: 'warning',
  Done: 'positive',
  Failed: 'negative',
}

export const youTubeStatusLabel = (download: YouTubeDownloadItem): string => {
  if (download.status !== 'Downloading' || download.progress === null) {
    return statusLabels[download.status]
  }

  // All downloaded: it's being tagged, then Navidrome scans for it
  return download.progress >= 1 ? 'ADDING TO LIBRARY' : `DOWNLOADING · ${Math.round(download.progress * 100)}%`
}

export const youTubeStatusTone = (status: YouTubeDownloadStatus): StatusTone => statusTones[status]

const videos = (count: number): string => (count === 1 ? '1 video' : `${count} videos`)

export const youTubeDownloadSubtitle = (download: YouTubeDownloadItem): string => {
  const parts = [download.channel, download.itemCount > 1 ? videos(download.itemCount) : null].filter((part) => part !== null)
  return parts.length > 0 ? parts.join(' · ') : 'YouTube'
}

export const isYouTubeDownloadActive = (download: YouTubeDownloadItem): boolean =>
  download.status === 'Queued' || download.status === 'Downloading'

/** Downloads that were still going last time and are now saved, so the library has something new */
export const newlySavedDownloads = (previous: YouTubeDownloadItem[], current: YouTubeDownloadItem[]): YouTubeDownloadItem[] => {
  const active = new Set(previous.filter(isYouTubeDownloadActive).map((download) => download.id))
  return current.filter((download) => download.status === 'Done' && active.has(download.id))
}
