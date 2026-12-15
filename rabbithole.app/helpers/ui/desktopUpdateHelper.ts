import { DesktopUpdateStatus } from '@/interfaces/desktop/DesktopBridge'

/** What the desktop app's update button does now: check, install a downloaded update, or nothing while it's busy */
export type DesktopUpdateAction = 'check' | 'install' | 'busy' | 'none'

/** The line under the version in Settings */
export function desktopUpdateHint(status: DesktopUpdateStatus): string {
  switch (status.state) {
    case 'unavailable':
      return 'Only the installed app updates itself'
    case 'idle':
      return 'Checks for updates when it opens and every few hours'
    case 'checking':
      return 'Checking for updates'
    case 'upToDate':
      return 'You have the latest version'
    case 'downloading':
      return `Downloading version ${status.newVersion ?? ''}${status.percent !== null ? ` (${status.percent}%)` : ''}`
    case 'ready':
      return `Version ${status.newVersion ?? ''} is ready. Restart Rabbithole to finish updating`
    case 'failed':
      return 'Couldn\'t check for updates. Check you\'re online and try again'
  }
}

export function desktopUpdateAction(status: DesktopUpdateStatus): DesktopUpdateAction {
  switch (status.state) {
    case 'unavailable':
      return 'none'
    case 'checking':
    case 'downloading':
      return 'busy'
    case 'ready':
      return 'install'
    default:
      return 'check'
  }
}
