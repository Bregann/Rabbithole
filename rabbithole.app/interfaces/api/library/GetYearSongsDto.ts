import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetYearSongsDto {
  /** Oldest first, then by artist, album and track */
  songs: SongItem[]
  /** True when the years hold more songs than one request returns, so songs is a random selection of them */
  isSample: boolean
}
