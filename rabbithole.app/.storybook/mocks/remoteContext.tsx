import { useWorld, worldActions } from '../world/world'

// Stands in for '@/context/remoteContext': other devices come from the story world
export function RemoteProvider({ children }: { children: React.ReactNode }) {
  return children
}

export function useRemote() {
  return { ...useWorld().remote, ...worldActions.remote }
}
