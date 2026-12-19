import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetStationDto {
  name: string
  /** The host's name, or null when stations play without a host */
  hostName: string | null
  /** Songs with the host's clips (kind HostClip) between them */
  items: SongItem[]
}
