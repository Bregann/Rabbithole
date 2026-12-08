import { RemoteCommandType } from '@/interfaces/api/enums/RemoteCommandType'

export interface RemoteCommandDto {
  type: RemoteCommandType
  /** The device that sent it */
  fromDeviceId: string
  positionSeconds: number | null
  volume: number | null
  toDeviceId: string | null
}
