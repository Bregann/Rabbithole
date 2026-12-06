import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'

export interface GetCastLinksRequest {
  songs: CastLinkSongItem[]
  /** The quality the speaker should stream at */
  quality: StreamQuality
}

export interface CastLinkSongItem {
  songId: string
  coverArtId: string | null
}
