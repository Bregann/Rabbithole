import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetRadioDto {
  name: string
  songs: SongItem[]
}
