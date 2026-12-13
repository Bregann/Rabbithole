import { NativeModule, requireOptionalNativeModule } from 'expo'

/** A Cast device (Chromecast, Google/Nest speaker, speaker group) as Android's MediaRouter sees it */
export interface CastRouteDevice {
  /** The MediaRouter route, which is what select takes */
  routeId: string
  /** The Cast SDK's device id; null when the route doesn't carry one */
  deviceId: string | null
  name: string
  model: string | null
  hasScreen: boolean
}

type CastScanEvents = {
  /** The Cast devices changed while scanning (and once straight after start) */
  onDevicesChanged: (_event: { devices: CastRouteDevice[] }) => void
}

declare class CastScanModule extends NativeModule<CastScanEvents> {
  /** Starts an active scan for Cast devices */
  start(): Promise<void>
  stop(): Promise<void>
  getDevices(): Promise<CastRouteDevice[]>
  /**
   * Casts to the device, as the Cast button would; the session then comes through react-native-google-cast's
   * SessionManager. False when the device has gone
   */
  select(_routeId: string): Promise<boolean>
}

/** Null in a build made before this module was added (or on the web) */
export const castScan = requireOptionalNativeModule<CastScanModule>('CastScan')
