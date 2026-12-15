import { BrowserWindow, ipcMain, WebContents } from 'electron'
import { IpcChannels, TaskbarPlayback } from '../../shared/bridgeTypes'
import { showThumbarButtons } from '../taskbar/thumbarButtons'
import { assertTrustedSender } from './trustedSender'

const watched = new WeakSet<WebContents>()

/** The page's player state, checked: it comes from a web page */
const readPlayback = (value: unknown): TaskbarPlayback | null => {
  if (value === null || typeof value !== 'object') {
    return null
  }

  const playback = value as Record<string, unknown>
  return {
    hasSong: playback.hasSong === true,
    isPlaying: playback.isPlaying === true,
    canGoPrevious: playback.canGoPrevious === true,
    canGoNext: playback.canGoNext === true,
  }
}

/** The taskbar thumbnail's play controls for the page: it says what's playing, the buttons send commands back */
export function registerTaskbarIpc() {
  ipcMain.handle(IpcChannels.TaskbarSetPlayback, (event, playback: unknown) => {
    assertTrustedSender(event)
    const contents = event.sender
    const window = BrowserWindow.fromWebContents(contents)

    if (window === null) {
      return
    }

    const send = (command: string) => {
      if (!contents.isDestroyed()) {
        contents.send(IpcChannels.TaskbarCommand, command)
      }
    }

    // A reload starts the page over with nothing playing, so the buttons go until it says otherwise
    if (!watched.has(contents)) {
      watched.add(contents)
      contents.on('did-navigate', () => showThumbarButtons(window, null, send))
    }

    showThumbarButtons(window, readPlayback(playback), send)
  })
}
