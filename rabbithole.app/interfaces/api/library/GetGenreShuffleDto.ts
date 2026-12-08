import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetGenreShuffleDto {
  /** A random batch from the whole genre, not just the songs the page has loaded */
  songs: SongItem[]
}
