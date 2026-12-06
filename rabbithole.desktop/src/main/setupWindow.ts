import { BrowserWindow } from 'electron'
import { join } from 'path'

let setupWindow: BrowserWindow | null = null

/** The first-run page that asks for the server's address (also File > Change server) */
export function showSetupWindow() {
  if (setupWindow !== null) {
    setupWindow.focus()
    return
  }

  setupWindow = new BrowserWindow({
    width: 480,
    height: 400,
    resizable: false,
    autoHideMenuBar: true,
    title: 'Rabbithole',
    backgroundColor: '#0f0f12',
    webPreferences: {
      preload: join(__dirname, '..', 'preload', 'setupPreload.js'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
    },
  })

  setupWindow.on('closed', () => {
    setupWindow = null
  })

  void setupWindow.loadFile(join(__dirname, '..', '..', 'setup', 'setup.html'))
}

export function closeSetupWindow() {
  setupWindow?.close()
}
