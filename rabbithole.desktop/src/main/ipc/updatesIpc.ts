import { ipcMain, WebContents } from 'electron'
import { IpcChannels } from '../../shared/bridgeTypes'
import { checkForUpdatesNow, getUpdateStatus, installUpdate, onUpdateStatus } from '../updater'
import { assertTrustedSender } from './trustedSender'

// Pages that asked for the status, sent each change until they close
const subscribers = new Set<WebContents>()

/** The app's version and updates, for the page's Settings: what's happening, check now, restart to update */
export function registerUpdatesIpc() {
  onUpdateStatus((status) => {
    subscribers.forEach((contents) => contents.send(IpcChannels.UpdatesStatus, status))
  })

  ipcMain.handle(IpcChannels.UpdatesGetStatus, (event) => {
    assertTrustedSender(event)
    const contents = event.sender

    if (!subscribers.has(contents)) {
      subscribers.add(contents)
      contents.once('destroyed', () => subscribers.delete(contents))
    }

    return getUpdateStatus()
  })

  ipcMain.handle(IpcChannels.UpdatesCheck, (event) => {
    assertTrustedSender(event)
    checkForUpdatesNow()
  })

  ipcMain.handle(IpcChannels.UpdatesInstall, (event) => {
    assertTrustedSender(event)
    installUpdate()
  })
}
