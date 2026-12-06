import { AudioEngine } from '@/interfaces/AudioEngine'
import { audioEngine } from '@/player/audioEngine'

type Listener = () => void

let active: AudioEngine = audioEngine
const listeners = new Set<Listener>()

/**
 * Which engine the player drives: this device's speaker (audioEngine) or a cast session. The player context
 * reads it with useSyncExternalStore and hands playback over (same song, same position) when it changes.
 */
export const activeEngine = {
  get: (): AudioEngine => active,
  subscribe: (listener: Listener) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
  /** Plays through `engine` from now on */
  set: (engine: AudioEngine) => {
    if (engine === active) {
      return
    }

    active = engine
    listeners.forEach((listener) => listener())
  },
  /** Back to this device's speaker, e.g. when a cast session ends */
  reset: () => activeEngine.set(audioEngine),
}
