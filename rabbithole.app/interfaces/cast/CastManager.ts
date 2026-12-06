import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastState } from '@/interfaces/cast/CastState'

/**
 * Finds devices and moves playback to them. Implemented per platform in cast/ (native: Chromecast; web: not yet).
 * While connected, the device's engine is the active engine, so the player drives it like this device's speaker.
 */
export interface CastManager {
  getState: () => CastState
  subscribe: (_listener: () => void) => () => void
  /** Picks up a session still running from before the app restarted. Safe to call more than once */
  init: () => void
  /** Looks for devices until the returned function is called */
  startDiscovery: () => () => void
  connect: (_device: CastDevice) => void
  /** Stops playing on the device; playback comes back to this device, paused */
  disconnect: () => void
}
