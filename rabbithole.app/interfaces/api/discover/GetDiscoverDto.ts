import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'

export interface GetDiscoverDto {
  /** Null until the user links ListenBrainz in Settings; the lists are empty then */
  listenBrainzUsername: string | null
  madeForYou: MadeForYouPlaylistItem[]
  topArtists: TopArtistItem[]
}

export interface MadeForYouPlaylistItem {
  id: string
  name: string
  /** weekly-exploration, weekly-jams, daily-jams, top-discoveries-of-2025, ... */
  kind: string
  description: string | null
  createdAt: string
}

export interface TopArtistItem {
  name: string
  listenCount: number
  libraryArtist: ArtistSummaryItem | null
}
