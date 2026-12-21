import { useDeviceSettings } from '@/context/deviceSettingsContext'

/** The speed episodes and audiobooks play at on this device, and the action that changes it */
export function useSpokenSpeed() {
  const { spokenSpeed, setSpokenSpeed } = useDeviceSettings()

  return { speed: spokenSpeed, setSpeed: setSpokenSpeed }
}
