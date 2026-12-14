import { useWorld, worldActions } from '../world/world'

// Stands in for '@/context/deviceSettingsContext'
export const preloadOptions = [0, 3, 5, 10]

export function DeviceSettingsProvider({ children }: { children: React.ReactNode }) {
  return children
}

export function useDeviceSettings() {
  return { ...useWorld().settings, ...worldActions.settings }
}
