import type { TaskbarPlayback } from '@/interfaces/desktop/DesktopBridge'
import type { RepeatMode } from '@/interfaces/player/RepeatMode'

interface PlayerSnapshot {
  hasSong: boolean
  isPlaying: boolean
  index: number
  queueLength: number
  repeat: RepeatMode
}

/** What the taskbar buttons show. Previous always works (it starts the song again); next needs a song after this one */
export const toTaskbarPlayback = ({ hasSong, isPlaying, index, queueLength, repeat }: PlayerSnapshot): TaskbarPlayback => ({
  hasSong,
  isPlaying,
  canGoPrevious: hasSong,
  canGoNext: hasSong && (index < queueLength - 1 || repeat === 'all'),
})
