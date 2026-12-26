import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetPlayQueueDto {
  songs: SongItem[]
  currentSongId: string | null
  positionMs: number
  /** When it was last saved, by any device */
  changedAt: string | null
}
