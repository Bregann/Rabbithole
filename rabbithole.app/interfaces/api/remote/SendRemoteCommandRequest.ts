import { RemoteCommandType } from '@/interfaces/api/enums/RemoteCommandType'

export interface SendRemoteCommandRequest {
  targetDeviceId: string
  type: RemoteCommandType
  /** For Seek */
  positionSeconds?: number | null
  /** For SetVolume, 0 to 1 */
  volume?: number | null
  /** For TransferOut: the device to carry on playing */
  toDeviceId?: string | null
}
