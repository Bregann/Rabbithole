import { app } from 'electron'
import { existsSync, readFileSync, writeFileSync } from 'fs'
import { join } from 'path'

export const DEFAULT_SERVER_URL = 'https://rabbithole.bregan.me'

interface Settings {
  serverUrl: string | null
}

const settingsPath = () => join(app.getPath('userData'), 'settings.json')

/** The desktop app's own settings, kept in its user data folder */
export function loadSettings(): Settings {
  try {
    if (existsSync(settingsPath())) {
      const saved = JSON.parse(readFileSync(settingsPath(), 'utf8')) as Partial<Settings>
      return { serverUrl: typeof saved.serverUrl === 'string' ? saved.serverUrl : null }
    }
  } catch {
    // A damaged file is treated as a first run
  }

  return { serverUrl: null }
}

export function saveSettings(settings: Settings) {
  writeFileSync(settingsPath(), JSON.stringify(settings, null, 2))
}

/** The server's origin from what was typed: https unless it says otherwise, no path. Null when it isn't a URL */
export function normaliseServerUrl(typed: string): string | null {
  const trimmed = typed.trim()

  if (trimmed === '') {
    return null
  }

  try {
    const url = new URL(/^https?:\/\//i.test(trimmed) ? trimmed : `https://${trimmed}`)
    return url.protocol === 'https:' || url.protocol === 'http:' ? url.origin : null
  } catch {
    return null
  }
}
