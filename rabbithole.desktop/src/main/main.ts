import { app, BrowserWindow } from 'electron'
import { setAppMenu } from './appMenu'
import { registerChromecastIpc } from './ipc/chromecastIpc'
import { registerDiscordIpc } from './ipc/discordIpc'
import { registerLocalNetworkIpc } from './ipc/localNetworkIpc'
import { registerSetupIpc } from './ipc/setupIpc'
import { registerTaskbarIpc } from './ipc/taskbarIpc'
import { registerUpdatesIpc } from './ipc/updatesIpc'
import { focusMainWindow, hasMainWindow, showServer } from './mainWindow'
import { loadSettings } from './settings'
import { closeSetupWindow, showSetupWindow } from './setupWindow'
import { startUpdater } from './updater'

// One copy at a time: opening it again brings the running one forward
if (!app.requestSingleInstanceLock()) {
  app.quit()
} else {
  app.on('second-instance', focusMainWindow)

  app.whenReady().then(() => {
    setAppMenu()
    registerLocalNetworkIpc()
    registerChromecastIpc()
    registerDiscordIpc()
    registerTaskbarIpc()
    registerUpdatesIpc()
    registerSetupIpc((serverUrl) => {
      showServer(serverUrl)
      closeSetupWindow()
    })

    const { serverUrl } = loadSettings()

    if (serverUrl === null) {
      showSetupWindow()
    } else {
      showServer(serverUrl)
    }

    startUpdater()
  })

  app.on('window-all-closed', () => {
    app.quit()
  })

  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0 && !hasMainWindow()) {
      const { serverUrl } = loadSettings()

      if (serverUrl === null) {
        showSetupWindow()
      } else {
        showServer(serverUrl)
      }
    }
  })
}
