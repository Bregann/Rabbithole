import { ipcMain } from 'electron'
import { IpcChannels } from '../../shared/bridgeTypes'
import { DEFAULT_SERVER_URL, loadSettings, normaliseServerUrl, saveSettings } from '../settings'

const CHECK_TIMEOUT_MS = 8000

/** The first-run page's two calls. `onSaved` opens the server once its address is saved */
export function registerSetupIpc(onSaved: (_serverUrl: string) => void) {
  ipcMain.handle(IpcChannels.SetupGet, () => ({ serverUrl: loadSettings().serverUrl ?? DEFAULT_SERVER_URL }))

  // Resolves with an error to show, or null once saved
  ipcMain.handle(IpcChannels.SetupSave, async (_event, typed: unknown): Promise<string | null> => {
    const serverUrl = normaliseServerUrl(String(typed ?? ''))

    if (serverUrl === null) {
      return "That isn't a web address"
    }

    try {
      await fetch(serverUrl, { method: 'GET', signal: AbortSignal.timeout(CHECK_TIMEOUT_MS) })
    } catch {
      return `Can't reach ${serverUrl}`
    }

    saveSettings({ serverUrl })
    onSaved(serverUrl)
    return null
  })
}
