import { RemoteDeviceKind } from '@/interfaces/api/enums/RemoteDeviceKind'

export interface RegisterDeviceRequest {
  /** Stays the same for an install of the app, so a reconnect replaces the old entry */
  deviceId: string
  name: string
  kind: RemoteDeviceKind
}
