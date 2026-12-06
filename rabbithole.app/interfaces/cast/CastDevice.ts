export type CastDeviceKind = 'chromecast' | 'dlna' | 'sonos'

/** A speaker or TV on the home network that the app can play to */
export interface CastDevice {
  /** Unique across kinds */
  id: string
  kind: CastDeviceKind
  name: string
  /** The model, e.g. "Google Nest Mini"; null when the device doesn't say */
  model: string | null
  /** True for TVs and other devices with a screen */
  hasScreen: boolean
}
