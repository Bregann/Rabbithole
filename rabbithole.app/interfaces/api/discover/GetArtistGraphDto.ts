import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'

export interface GetArtistGraphDto {
  centre: GraphArtistItem
  /** The first ring (related to the centre) then the second */
  artists: GraphArtistItem[]
  links: GraphLinkItem[]
}

export interface GraphArtistItem {
  deezerId: number
  name: string
  pictureUrl: string | null
  fanCount: number
  /** 0 for the centre, 1 for related artists, 2 for theirs */
  ring: number
  /** Set when the library has the artist */
  libraryArtist: ArtistSummaryItem | null
}

export interface GraphLinkItem {
  fromId: number
  toId: number
}
