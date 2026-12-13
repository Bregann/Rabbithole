import { formatDuration } from '@/helpers/ui/formatHelper'
import { StatusTone } from '@/helpers/ui/requestHelper'
import { YouTubeDownloadStatus } from '@/interfaces/api/enums/YouTubeDownloadStatus'
import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { GetYouTubeInfoDto } from '@/interfaces/api/requests/GetYouTubeInfoDto'

const youTubeLink = /^https?:\/\/(www\.|m\.|music\.)?(youtube\.com|youtu\.be)\/\S+$/i

/** Worth asking the server about: the server does the real check */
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

export const youTubeStatusLabel = (download: YouTubeDownloadItem): string =>
  download.status === 'Downloading' && download.progress !== null
    ? `DOWNLOADING · ${Math.round(download.progress * 100)}%`
    : statusLabels[download.status]

export const youTubeStatusTone = (status: YouTubeDownloadStatus): StatusTone => statusTones[status]

const videos = (count: number): string => (count === 1 ? '1 video' : `${count} videos`)

/** "Playlist · 12 videos" (or "the first 100 of 150"), or a video's length */
export const youTubeInfoMeta = (info: GetYouTubeInfoDto): string => {
  if (info.isPlaylist) {
    return info.totalCount !== null ? `Playlist · the first ${info.itemCount} of ${info.totalCount} videos` : `Playlist · ${videos(info.itemCount)}`
  }

  return info.durationSeconds !== null ? `Video · ${formatDuration(info.durationSeconds)}` : 'Video'
}

export const youTubeDownloadSubtitle = (download: YouTubeDownloadItem): string => {
  const parts = [download.channel, download.itemCount > 1 ? videos(download.itemCount) : null].filter((part) => part !== null)
  return parts.length > 0 ? parts.join(' · ') : 'YouTube'
}

export const isYouTubeDownloadActive = (download: YouTubeDownloadItem): boolean =>
  download.status === 'Queued' || download.status === 'Downloading'
