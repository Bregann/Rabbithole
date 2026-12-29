import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { SongItem } from '@/interfaces/api/shared/SongItem'

/**
 * Rabbithole in the car (Android Auto). The car has a player and a sign-in of its own, so it plays with the app
 * closed; the app links it, hands it the queue when the car connects and takes the queue back afterwards.
 * Nothing happens on the web.
 */
export interface CarLink {
  /** Gives the car its own sign-in if it has none, and keeps its stream quality in step with the app's */
  link: (_quality: StreamQuality) => Promise<void>
  /** The loudness (LUFS) the car evens songs out to, the same as the app's. Null when levelling is off */
  setTargetLoudness: (_target: number | null) => Promise<void>
  /** Revokes the car's sign-in, on signing out */
  unlink: () => Promise<void>
  /** Calls back when a car connects; returns the unsubscribe */
  onCarConnected: (_listener: () => void) => () => void
  /** Carries on the queue in the car. False when no car is connected */
  handOff: (_songs: SongItem[], _index: number, _positionMs: number, _play: boolean) => Promise<boolean>
  /** True when the car played since the app last had the queue, so the app should load the saved queue */
  takeBack: () => Promise<boolean>
}
