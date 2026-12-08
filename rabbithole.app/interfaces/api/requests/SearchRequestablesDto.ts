import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'

export interface SearchRequestablesDto {
  artists: RequestableArtistItem[]
  albums: RequestableAlbumItem[]
}

export interface RequestableArtistItem {
  foreignArtistId: string
  name: string
  disambiguation: string | null
  artistType: string | null
  imageUrl: string | null
  genres: string[]
  /** Set when the library already has the artist */
  libraryArtist: ArtistSummaryItem | null
  /** Set when someone has already requested the artist */
  requestId: number | null
}

export interface RequestableAlbumItem {
  foreignAlbumId: string
  title: string
  artistName: string
  foreignArtistId: string
  year: number | null
  albumType: string | null
  coverUrl: string | null
  /** Set when the library already has the album */
  libraryAlbumId: string | null
  /** Set when someone has already requested the album */
  requestId: number | null
}
