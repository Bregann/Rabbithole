import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface SearchLibraryDto {
  artists: ArtistSummaryItem[]
  albums: AlbumSummaryItem[]
  songs: SongItem[]
}
