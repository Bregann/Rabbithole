import { CastDevice } from '@/interfaces/cast/CastDevice'

export type CastConnectionStatus = 'idle' | 'connecting' | 'connected'

export interface CastState {
  /** False where this platform can't cast yet (the web app for now) */
  available: boolean
  /** Devices found by the discovery that's running, if any */
  devices: CastDevice[]
  status: CastConnectionStatus
  /** The device being connected to or played on; null while idle */
  device: CastDevice | null
}
