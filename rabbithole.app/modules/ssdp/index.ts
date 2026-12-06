import { requireOptionalNativeModule } from 'expo'

export interface SsdpReply {
  /** The device description's URL */
  location: string
  /** The search target the device answered */
  st: string
  usn: string
  server: string
  /** The IP address the reply came from */
  address: string
}

interface SsdpModule {
  /** Sends an M-SEARCH for each target and returns the replies (one per device service) received within the timeout */
  search: (_searchTargets: string[], _timeoutMs: number) => Promise<SsdpReply[]>
}

/** Null in a build made before this module was added (or on the web) */
export const ssdp = requireOptionalNativeModule<SsdpModule>('Ssdp')
