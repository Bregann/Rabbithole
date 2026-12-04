import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetPlayQueueDto {
  songs: SongItem[]
  currentSongId: string | null
  positionMs: number
}
