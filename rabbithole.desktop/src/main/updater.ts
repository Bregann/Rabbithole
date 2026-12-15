import { app, Notification } from 'electron'
import { autoUpdater } from 'electron-updater'
import { UpdateStatus } from '../shared/bridgeTypes'

// While it's open as well as at the start, so a copy left running for days still hears about a release
const CHECK_EVERY_MS = 4 * 60 * 60 * 1000

type StatusListener = (_status: UpdateStatus) => void

let status: UpdateStatus = {
  version: app.getVersion(),
  state: app.isPackaged ? 'idle' : 'unavailable',
  newVersion: null,
  percent: null,
  checkedAt: null,
}

const listeners = new Set<StatusListener>()

const setStatus = (changes: Partial<UpdateStatus>) => {
  status = { ...status, ...changes }
  listeners.forEach((listener) => listener(status))
}

export function getUpdateStatus(): UpdateStatus {
  return status
}

/** Returns the function that stops listening */
export function onUpdateStatus(listener: StatusListener) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

/** Looks for a newer release, which then downloads by itself. Does nothing once one is waiting to install */
export function checkForUpdatesNow() {
  if (status.state === 'unavailable' || status.state === 'checking' || status.state === 'downloading' || status.state === 'ready') {
    return
  }

  autoUpdater.checkForUpdates().catch(() => {
    // Offline, or GitHub unreachable: the error event marks it failed, and the next check tries again
  })
}

/** Closes the app, installs the downloaded update and opens it again */
export function installUpdate() {
  if (status.state === 'ready') {
    autoUpdater.quitAndInstall(true, true)
  }
}

/**
 * Installed copies update themselves from GitHub Releases (release-desktop.yml publishes there): a check at the start
 * and every few hours, a download in the background, and the install when the app next closes or the page asks
 */
export function startUpdater() {
  if (!app.isPackaged) {
    return
  }

  autoUpdater.on('checking-for-update', () => setStatus({ state: 'checking' }))
  autoUpdater.on('update-not-available', () => setStatus({ state: 'upToDate', newVersion: null, percent: null, checkedAt: Date.now() }))
  autoUpdater.on('update-available', (info) => setStatus({ state: 'downloading', newVersion: info.version, percent: 0, checkedAt: Date.now() }))
  autoUpdater.on('download-progress', (progress) => setStatus({ state: 'downloading', percent: Math.floor(progress.percent) }))
  autoUpdater.on('update-downloaded', (info) => {
    setStatus({ state: 'ready', newVersion: info.version, percent: null })

    if (Notification.isSupported()) {
      new Notification({ title: 'Rabbithole update ready', body: `Version ${info.version} installs when Rabbithole restarts` }).show()
    }
  })
  autoUpdater.on('error', () => setStatus({ state: 'failed', percent: null, checkedAt: Date.now() }))

  checkForUpdatesNow()
  setInterval(checkForUpdatesNow, CHECK_EVERY_MS)
}
