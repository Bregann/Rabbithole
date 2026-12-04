import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetArtistDto {
  id: string
  name: string
  coverArtId: string | null
  albumCount: number
  isFavourite: boolean
  popularSongs: SongItem[]
  albums: AlbumSummaryItem[]
}
