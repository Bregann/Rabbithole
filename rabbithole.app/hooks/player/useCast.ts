import { castManager } from '@/cast/castManager'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastState } from '@/interfaces/cast/CastState'
import { useEffect, useSyncExternalStore } from 'react'

interface UseCast extends CastState {
  connect: (_device: CastDevice) => void
  /** Stops casting; playback comes back to this device, paused */
  disconnect: () => void
}

/** The cast state (devices, the one playing) and the actions to change it */
export function useCast(): UseCast {
  const state = useSyncExternalStore(castManager.subscribe, castManager.getState, castManager.getState)
  return { ...state, connect: castManager.connect, disconnect: castManager.disconnect }
}

/** Looks for devices while `active` (e.g. while the device picker is open) */
export function useCastDiscovery(active: boolean): void {
  useEffect(() => (active ? castManager.startDiscovery() : undefined), [active])
}

/** Once, at the app's root: picks up a cast session still running from before the app restarted */
export function useCastInit(): void {
  useEffect(() => castManager.init(), [])
}
