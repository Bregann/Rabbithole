import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { PlaySource } from '@/interfaces/player/PlaySource'

export const qualityLabels: Record<StreamQuality, string> = {
  Original: 'ORIGINAL',
  High: 'MP3 320',
  Medium: 'MP3 192',
  Low: 'MP3 128',
}

export const qualityDescriptions: Record<StreamQuality, string> = {
  Original: 'Whatever the file is. Best on Wi-Fi',
  High: '320 kbps. Sounds the same to most ears',
  Medium: '192 kbps. Good on mobile data',
  Low: '128 kbps. Saves the most data',
}

export const playSourceLabel = (source: PlaySource | null): string => {
  switch (source?.kind) {
    case 'album':
      return 'PLAYING FROM ALBUM'
    case 'playlist':
      return 'PLAYING FROM PLAYLIST'
    case 'artist':
      return 'PLAYING FROM ARTIST'
    case 'liked':
      return 'PLAYING FROM LIKED SONGS'
    case 'search':
      return 'PLAYING FROM SEARCH'
    case 'shuffle':
      return 'SHUFFLING'
    default:
      return 'NOW PLAYING'
  }
}

/** Scrobble once half the song (or four minutes) has been heard, as Last.fm and ListenBrainz expect */
export const scrobbleThresholdSeconds = (durationSeconds: number): number =>
  Math.min(240, Math.max(1, durationSeconds / 2))
