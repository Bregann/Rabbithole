import { BrowserWindow, dialog, shell } from 'electron'
import { join } from 'path'
import { setTrustedOrigin } from './ipc/trustedSender'
import { showSetupWindow } from './setupWindow'

let mainWindow: BrowserWindow | null = null
let serverOrigin: string | null = null

const openExternally = (url: string) => {
  if (/^https?:\/\//i.test(url)) {
    void shell.openExternal(url)
  }
}

const createWindow = () => {
  const window = new BrowserWindow({
    width: 1280,
    height: 820,
    minWidth: 400,
    minHeight: 500,
    title: 'Rabbithole',
    backgroundColor: '#0f0f12',
    autoHideMenuBar: true,
    webPreferences: {
      preload: join(__dirname, '..', 'preload', 'preload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
    },
  })

  // Links away from the server open in the browser
  window.webContents.setWindowOpenHandler(({ url }) => {
    openExternally(url)
    return { action: 'deny' }
  })

  window.webContents.on('will-navigate', (event, url) => {
    if (serverOrigin === null || new URL(url).origin !== serverOrigin) {
      event.preventDefault()
      openExternally(url)
    }
  })

  window.webContents.on('did-fail-load', (_event, errorCode, _description, url, isMainFrame) => {
    // -3 is a load that was replaced by another, not a failure
    if (!isMainFrame || errorCode === -3) {
      return
    }

    void dialog.showMessageBox(window, {
      type: 'error',
      message: "Can't reach Rabbithole",
      detail: `${url} didn't answer. Check you're online, or change the server's address.`,
      buttons: ['Try again', 'Change server'],
      defaultId: 0,
    }).then(({ response }) => {
      if (response === 0) {
        window.webContents.reload()
      } else {
        showSetupWindow()
      }
    })
  })

  window.on('closed', () => {
    mainWindow = null
  })

  return window
}

/** Shows the web app from the server, in the one main window */
export function showServer(serverUrl: string) {
  serverOrigin = new URL(serverUrl).origin
  setTrustedOrigin(serverOrigin)
  mainWindow ??= createWindow()
  void mainWindow.loadURL(serverUrl)
  mainWindow.show()
}

export function focusMainWindow() {
  if (mainWindow !== null) {
    if (mainWindow.isMinimized()) {
      mainWindow.restore()
    }

    mainWindow.focus()
  }
}

export function hasMainWindow() {
  return mainWindow !== null
}
