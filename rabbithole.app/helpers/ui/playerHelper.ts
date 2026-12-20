import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { CacheStatus } from '@/interfaces/player/CacheStatus'
import { SongItem } from '@/interfaces/api/shared/SongItem'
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
    case 'radio':
      return 'PLAYING RADIO'
    case 'genre':
      return 'PLAYING FROM GENRE'
    case 'years':
      return 'PLAYING FROM RELEASE YEAR'
    case 'suggestions':
      return 'PLAYING SUGGESTIONS'
    case 'recent':
      return 'PLAYING FROM RECENTLY PLAYED'
    case 'podcast':
      return 'PLAYING PODCAST'
    case 'audiobook':
      return 'PLAYING AUDIOBOOK'
    case 'station':
      return 'ON AIR'
    default:
      return 'NOW PLAYING'
  }
}

/** Saved on the device, downloaded or cached: it plays without the network */
export const isOnDevice = (status: CacheStatus): boolean => status === 'downloaded' || status === 'cached'

/** "Artist · Album" for a song, "Author · Book" for an audiobook; an episode's podcast stands in for both, so it's named once */
export const songByline = (song: SongItem): string =>
  (song.kind === 'Episode' ? song.artistName : `${song.artistName} · ${song.albumName}`)

/** Episodes and audiobooks: they get skip and speed controls, keep their place, and aren't scrobbled */
export const isSpokenWord = (song: SongItem | null): boolean => song !== null && (song.kind === 'Episode' || song.kind === 'AudiobookPart')

/** A song from the library: only these can be favourited or have lyrics (not episodes, audiobooks or a station host's clips) */
export const isLibrarySong = (song: SongItem | null): boolean => song !== null && song.kind === 'Song'

/** Anything that isn't a song from the library: episodes, audiobooks and a station host's clips aren't scrobbled */
export const isScrobbled = (song: SongItem): boolean => isLibrarySong(song)

/** Whether the song's byline goes somewhere: its artist, or the podcast or audiobook it's from */
export const hasBylineLink = (song: SongItem): boolean =>
  song.artistId !== null || song.podcastId !== null || song.audiobookId !== null
