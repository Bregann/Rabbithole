import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { nextSpeed } from '@/helpers/ui/podcastHelper'

/** The speed episodes play at on this device, and the action that steps it on */
export function useSpokenSpeed() {
  const { spokenSpeed, setSpokenSpeed } = useDeviceSettings()

  return { speed: spokenSpeed, cycleSpeed: () => setSpokenSpeed(nextSpeed(spokenSpeed)) }
}
