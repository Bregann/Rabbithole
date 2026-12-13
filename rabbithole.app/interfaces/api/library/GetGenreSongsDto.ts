import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetGenreSongsDto {
  songs: SongItem[]
  hasMore: boolean
}
