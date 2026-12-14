import { useWorld, worldActions } from '../world/world'

// Stands in for '@/context/playerContext': the queue and playback state come from the story world
export function PlayerProvider({ children }: { children: React.ReactNode }) {
  return children
}

export function usePlayer() {
  const { player } = useWorld()
  return { ...player, currentSong: player.queue[player.index] ?? null, ...worldActions.player }
}

export function usePlayerProgress() {
  return useWorld().progress
}
