import { useWorld, worldActions } from '../world/world'

// Stands in for '@/hooks/player/useCast': no discovery, the devices come from the story world
export function useCast() {
  return { ...useWorld().cast, ...worldActions.cast }
}

export function useCastDiscovery(_active: boolean): void {}

export function useCastInit(): void {}
