import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface UpdateDeviceStateRequest {
  currentSong: SongItem | null
  isPlaying: boolean
  /** Where the song had got to when this was sent */
  positionSeconds: number
  /** 0 to 1 */
  volume: number
}
