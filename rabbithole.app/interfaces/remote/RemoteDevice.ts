import { RemoteDeviceItem } from '@/interfaces/api/remote/GetRemoteDevicesDto'

/** Another of the user's devices, as this one last heard about it */
export interface RemoteDevice extends RemoteDeviceItem {
  /** When (this device's clock) its playback was last reported, to count its position on from */
  receivedAt: number
}
