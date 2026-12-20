import { MediaKind } from '@/interfaces/api/enums/MediaKind'

export interface SongItem {
  id: string
  title: string
  artistName: string
  artistId: string | null
  albumName: string
  albumId: string | null
  /** Set for an episode: the podcast its name links to, in place of an artist or album */
  podcastId: number | null
  /** Set for a part of an audiobook: the book its name links to */
  audiobookId: number | null
  coverArtId: string | null
  /** The original file's MIME type, e.g. audio/flac */
  contentType: string | null
  durationSeconds: number
  trackNumber: number | null
  isFavourite: boolean
  playCount: number
  /** Podcast episodes, audiobook parts and a station host's clips play through the same queue as songs */
  kind: MediaKind
}
