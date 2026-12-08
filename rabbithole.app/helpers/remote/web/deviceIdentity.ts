import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { browserDeviceName } from '@/helpers/ui/remoteHelper'
import { RemoteDeviceIdentity } from '@/interfaces/RemoteDeviceIdentity'

const userAgent = typeof navigator !== 'undefined' ? navigator.userAgent : ''

export const deviceIdentity: RemoteDeviceIdentity = desktopBridge !== null
  ? { kind: 'Desktop', name: 'Desktop app', accessToken: async () => null }
  : { kind: 'Web', name: browserDeviceName(userAgent), accessToken: async () => null }
