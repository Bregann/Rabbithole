import { useTaskbarControls } from '@/hooks/player/useTaskbarControls'

/**
 * Play controls on the desktop app's thumbnail in the Windows taskbar. Renders nothing: it's a component of its own so
 * the app's layout doesn't re-render with the player
 */
export default function TaskbarControls() {
  useTaskbarControls()
  return null
}
