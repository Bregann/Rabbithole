import { app } from 'electron'
import { autoUpdater } from 'electron-updater'

/** Installed copies update themselves from GitHub Releases (release-desktop.yml publishes there) */
export function checkForUpdates() {
  if (!app.isPackaged) {
    return
  }

  autoUpdater.checkForUpdatesAndNotify().catch(() => {
    // Offline, or GitHub unreachable: try again next start
  })
}
