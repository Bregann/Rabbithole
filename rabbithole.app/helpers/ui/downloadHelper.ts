import { formatCount, pluralise } from '@/helpers/ui/formatHelper'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'

// Roughly what each quality takes a second, for the size shown before a big download. Original is usually FLAC
const bytesPerSecond: Record<StreamQuality, number> = {
  Original: 110_000,
  High: 40_000,
  Medium: 24_000,
  Low: 16_000,
}

// Bigger than this asks first
export const LARGE_DOWNLOAD_BYTES = 1_000_000_000

/** 84_200_000 → "84 MB", 1_240_000_000 → "1.2 GB" */
export const formatBytes = (bytes: number): string => {
  if (bytes >= 1_000_000_000) {
    return `${(bytes / 1_000_000_000).toFixed(1)} GB`
  }

  if (bytes >= 1_000_000) {
    return `${Math.round(bytes / 1_000_000)} MB`
  }

  return `${Math.max(1, Math.round(bytes / 1_000))} KB`
}

export const estimateDownloadBytes = (songs: SongItem[], quality: StreamQuality): number =>
  songs.reduce((total, song) => total + song.durationSeconds, 0) * bytesPerSecond[quality]

/** Under a download in lists: "12 SONGS · 84 MB", "DOWNLOADING 3 OF 12", "11 OF 12 · WAITING FOR A CONNECTION" */
export const downloadStatusLabel = (status: CollectionDownloadStatus): string => {
  switch (status.state) {
    case 'downloaded':
      return `${pluralise(status.totalSongs, 'SONG')} · ${formatBytes(status.bytes).toUpperCase()}`
    case 'downloading':
      return `DOWNLOADING ${formatCount(status.downloadedSongs)} OF ${formatCount(status.totalSongs)}`
    case 'incomplete':
      return `${formatCount(status.downloadedSongs)} OF ${formatCount(status.totalSongs)} · WAITING FOR A CONNECTION`
    case 'none':
      return ''
  }
}

/** What the download button does next, for its label */
export const downloadButtonLabel = (status: CollectionDownloadStatus): string => {
  switch (status.state) {
    case 'none':
      return 'Download'
    case 'downloading':
      return `Downloading ${status.downloadedSongs} of ${status.totalSongs}. Stop and remove`
    case 'incomplete':
      return `${status.downloadedSongs} of ${status.totalSongs} downloaded. Try the rest again`
    case 'downloaded':
      return 'Downloaded. Remove download'
  }
}
