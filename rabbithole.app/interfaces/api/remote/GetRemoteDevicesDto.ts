import { RemoteDeviceKind } from '@/interfaces/api/enums/RemoteDeviceKind'
import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetRemoteDevicesDto {
  devices: RemoteDeviceItem[]
}

export interface RemoteDeviceItem {
  deviceId: string
  name: string
  kind: RemoteDeviceKind
  currentSong: SongItem | null
  isPlaying: boolean
  positionSeconds: number
  volume: number
}
