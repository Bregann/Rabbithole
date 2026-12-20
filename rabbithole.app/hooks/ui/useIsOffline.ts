import { connectionStatus } from '@/helpers/api/connectionStatus'
import { useSyncExternalStore } from 'react'

/** True while Rabbithole can't be reached: the last request got no answer */
export function useIsOffline(): boolean {
  return useSyncExternalStore(connectionStatus.subscribe, connectionStatus.isOffline, connectionStatus.isOffline)
}
