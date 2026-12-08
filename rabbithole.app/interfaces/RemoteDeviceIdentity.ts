import { RemoteDeviceKind } from '@/interfaces/api/enums/RemoteDeviceKind'

/** How this device introduces itself for remote control, and how it signs in to the live connection */
export interface RemoteDeviceIdentity {
  kind: RemoteDeviceKind
  /** e.g. "Pixel 8", "Chrome on Windows", "Desktop app" */
  name: string
  /** The token for the connection's query string; null on the web, which sends its cookie */
  accessToken: () => Promise<string | null>
}
