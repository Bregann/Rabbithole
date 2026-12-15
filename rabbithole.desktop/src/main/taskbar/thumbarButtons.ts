import { BrowserWindow, ThumbarButton } from 'electron'
import { TaskbarCommand, TaskbarPlayback } from '../../shared/bridgeTypes'
import { thumbarIcon } from './thumbarIcons'

/**
 * Previous, play or pause, and next under the window's thumbnail when the pointer is over it in the Windows taskbar.
 * Pressing one hands the command to the page, which plays through its own player. Only Windows has these
 */
export function showThumbarButtons(window: BrowserWindow, playback: TaskbarPlayback | null, onCommand: (_command: TaskbarCommand) => void) {
  if (process.platform !== 'win32' || window.isDestroyed()) {
    return
  }

  if (playback === null || !playback.hasSong) {
    window.setThumbarButtons([])
    return
  }

  const buttons: ThumbarButton[] = [
    {
      tooltip: 'Previous',
      icon: thumbarIcon('previous'),
      flags: playback.canGoPrevious ? [] : ['disabled'],
      click: () => onCommand('previous'),
    },
    {
      tooltip: playback.isPlaying ? 'Pause' : 'Play',
      icon: thumbarIcon(playback.isPlaying ? 'pause' : 'play'),
      click: () => onCommand('togglePlay'),
    },
    {
      tooltip: 'Next',
      icon: thumbarIcon('next'),
      flags: playback.canGoNext ? [] : ['disabled'],
      click: () => onCommand('next'),
    },
  ]

  window.setThumbarButtons(buttons)
}
