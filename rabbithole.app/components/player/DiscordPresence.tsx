import { useDiscordPresence } from '@/hooks/player/useDiscordPresence'

/**
 * Keeps Discord showing the song playing, in the desktop app. Renders nothing: it's a component of its own so the
 * player's progress only re-renders it, not the whole app
 */
export default function DiscordPresence() {
  useDiscordPresence()
  return null
}
