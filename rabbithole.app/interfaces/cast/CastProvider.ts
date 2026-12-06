import { AudioEngine } from '@/interfaces/AudioEngine'
import { CastDevice, CastDeviceKind } from '@/interfaces/cast/CastDevice'

export interface CastProviderEvents {
  onConnecting: (_device: CastDevice) => void
  /**
   * A session started, or (resumed) one still running from before the app restarted was picked up; play through
   * `engine`. A resumed session is adopted as it is rather than loaded with what this device was playing
   */
  onConnected: (_device: CastDevice, _engine: CastSessionEngine, _resumed: boolean) => void
  onDisconnected: () => void
  onFailed: (_device: CastDevice | null) => void
}

/** An engine bound to one cast session; dispose removes its listeners once the session is over */
export interface CastSessionEngine extends AudioEngine {
  dispose: () => void
}

/** One casting protocol (Chromecast, DLNA, Sonos): its devices and sessions */
export interface CastProvider {
  kind: CastDeviceKind
  /** False when this build can't use the protocol (e.g. an app built before its native code was added) */
  isSupported: () => boolean
  /** Reports the protocol's sessions from now on; returns the function that stops reporting */
  watch: (_events: CastProviderEvents) => () => void
  startDiscovery: (_onDevices: (_devices: CastDevice[]) => void) => () => void
  connect: (_device: CastDevice) => Promise<void>
  disconnect: () => Promise<void>
}
