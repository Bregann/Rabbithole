import { usePlayer } from '@/context/playerContext'
import { useResponsive } from '@/hooks/ui/useResponsive'

/** Page padding, leaving room at the bottom for the phone's floating mini player */
export function usePagePadding() {
  const { isDesktop } = useResponsive()
  const { currentSong } = usePlayer()

  if (isDesktop) {
    return { paddingTop: 28, paddingHorizontal: 36, paddingBottom: 40 }
  }

  return { paddingTop: 20, paddingHorizontal: 16, paddingBottom: currentSong !== null ? 92 : 24 }
}
