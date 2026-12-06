import { AudioEngine } from '@/interfaces/AudioEngine'
import { audioEngine } from '@/player/audioEngine'

type Listener = () => void

/**
 * How the player hands over to a new engine:
 * - resume: load the current song there where it had got to, still playing if it was (casting started)
 * - pause: the same, but paused, so it doesn't suddenly play out loud (casting stopped)
 * - adopt: leave the new engine as it is (a speaker still playing from before the app restarted)
 */
export type EngineHandOver = 'resume' | 'pause' | 'adopt'

let active: AudioEngine = audioEngine
let handOver: EngineHandOver = 'pause'
const listeners = new Set<Listener>()

const change = (engine: AudioEngine, how: EngineHandOver) => {
  if (engine === active) {
    return
  }

  active = engine
  handOver = how
  listeners.forEach((listener) => listener())
}

/**
 * Which engine the player drives: this device's speaker (audioEngine) or a cast session. The player context
 * reads it with useSyncExternalStore and hands playback over when it changes.
 */
export const activeEngine = {
  get: (): AudioEngine => active,
  subscribe: (listener: Listener) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
  /** How the last switch should hand over */
  handOver: (): EngineHandOver => handOver,
  /** Plays through `engine` from now on */
  set: (engine: AudioEngine, how: Exclude<EngineHandOver, 'pause'> = 'resume') => change(engine, how),
  /** Back to this device's speaker (a cast session ended), paused */
  reset: () => change(audioEngine, 'pause'),
}
