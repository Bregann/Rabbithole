import { worldActions } from '../world/world'

// Stands in for '@/context/songActionsContext'
export function SongActionsProvider({ children }: { children: React.ReactNode }) {
  return children
}

export const useSongActions = () => worldActions.songActions
