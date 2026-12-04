import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'

export interface GetAlbumsDto {
  albums: AlbumSummaryItem[]
  hasMore: boolean
}
