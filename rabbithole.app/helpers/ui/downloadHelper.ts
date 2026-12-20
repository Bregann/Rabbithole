import { formatBytes, formatCount, pluralise } from '@/helpers/ui/formatHelper'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import { DownloadKind } from '@/interfaces/downloads/DownloadedCollection'

// Roughly what each quality takes a second, for the size shown before a big download. Original is usually FLAC
const bytesPerSecond: Record<StreamQuality, number> = {
  Original: 110_000,
  High: 40_000,
  Medium: 24_000,
  Low: 16_000,
}

// Episodes and audiobooks are saved as they are, not at the download quality: spoken word is usually 64 to 128 kbps
const SPOKEN_BYTES_PER_SECOND = 12_000

// Bigger than this asks first
export const LARGE_DOWNLOAD_BYTES = 1_000_000_000

export const estimateDownloadBytes = (songs: SongItem[], quality: StreamQuality): number =>
  songs.reduce((total, song) => total + song.durationSeconds * (song.kind === 'Song' ? bytesPerSecond[quality] : SPOKEN_BYTES_PER_SECOND), 0)

/** What a download's songs are called in its label: an audiobook is a file or several, an episode is one episode */
const downloadUnits: Record<DownloadKind, string> = {
  album: 'SONG',
  playlist: 'SONG',
  liked: 'SONG',
  audiobook: 'FILE',
  episode: 'EPISODE',
}

/** Under a download in lists: "12 SONGS · 84 MB", "DOWNLOADING 3 OF 12", "11 OF 12 · WAITING FOR A CONNECTION" */
export const downloadStatusLabel = (status: CollectionDownloadStatus, kind: DownloadKind = 'album'): string => {
  switch (status.state) {
    case 'downloaded':
      return `${pluralise(status.totalSongs, downloadUnits[kind])} · ${formatBytes(status.bytes).toUpperCase()}`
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

/** The download button on an episode: one file, so no counts */
export const episodeDownloadLabel = (status: CollectionDownloadStatus): string => {
  switch (status.state) {
    case 'none':
      return 'Download episode'
    case 'downloading':
      return 'Downloading. Stop and remove'
    case 'incomplete':
      return "Didn't download. Try again"
    case 'downloaded':
      return 'Downloaded. Remove download'
  }
}
