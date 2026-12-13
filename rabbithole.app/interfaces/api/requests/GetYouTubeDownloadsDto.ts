import { YouTubeDownloadStatus } from '@/interfaces/api/enums/YouTubeDownloadStatus'

export interface GetYouTubeDownloadsDto {
  /** False until the YouTubeDownloadPath setting is set; the app hides YouTube then */
  enabled: boolean
  /** The signed-in user's downloads, newest first */
  downloads: YouTubeDownloadItem[]
}

export interface YouTubeDownloadItem {
  id: number
  url: string
  title: string
  channel: string | null
  thumbnailUrl: string | null
  itemCount: number
  status: YouTubeDownloadStatus
  /** 0 to 1 while downloading */
  progress: number | null
  /** Why it failed, or which of a playlist's videos couldn't be saved */
  message: string | null
  requestedAt: string
  finishedAt: string | null
}
