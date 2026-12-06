import { CastState } from '@/interfaces/cast/CastState'

type Listener = () => void

/** Holds the cast state for the platform's cast manager, so screens can read it with useSyncExternalStore */
export function createCastStateStore(initial: CastState) {
  let state = initial
  const listeners = new Set<Listener>()

  return {
    get: () => state,
    update: (changes: Partial<CastState>) => {
      state = { ...state, ...changes }
      listeners.forEach((listener) => listener())
    },
    subscribe: (listener: Listener) => {
      listeners.add(listener)
      return () => {
        listeners.delete(listener)
      }
    },
  }
}
