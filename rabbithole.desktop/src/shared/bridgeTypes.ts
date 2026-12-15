/**
 * What the preload exposes to the web app as window.rabbitholeDesktop. The web app has the same shapes in
 * rabbithole.app/interfaces/desktop/DesktopBridge.ts; change both together.
 */

export interface SsdpResponse {
  location: string
  st: string
  usn: string
  server: string
}

export interface LocalNetworkRequest {
  method: 'GET' | 'POST'
  headers?: Record<string, string>
  body?: string
}

export interface LocalNetworkResponse {
  status: number
  body: string
}

export interface ChromecastDevice {
  id: string
  name: string
  model: string | null
  host: string
  port: number
  hasScreen: boolean
}

/** One Cast protocol message; `data` is the JSON payload */
export interface CastMessage {
  sourceId: string
  destinationId: string
  namespace: string
  data: Record<string, unknown>
}

/** The song the page is playing, for Discord to show. Times are milliseconds since 1970 */
export interface DiscordNowPlaying {
  title: string
  artist: string
  album: string
  /** A short https link Discord can fetch with no sign-in; null shows the app's logo */
  coverArtUrl: string | null
  /** When the song would have started, had it played straight through to where it is now */
  startedAt: number
  endsAt: number
}

/** What the taskbar's thumbnail buttons show: previous, play or pause, next */
export interface TaskbarPlayback {
  /** False hides the buttons: nothing to control */
  hasSong: boolean
  isPlaying: boolean
  canGoPrevious: boolean
  canGoNext: boolean
}

/** A taskbar thumbnail button the user pressed, for the page to act on */
export type TaskbarCommand = 'previous' | 'togglePlay' | 'next'

/**
 * Where updating has got to. unavailable: a copy run from the source, which can't update itself. ready: the new
 * version is downloaded and installs when the app restarts
 */
export type UpdateState = 'unavailable' | 'idle' | 'checking' | 'upToDate' | 'downloading' | 'ready' | 'failed'

/** This copy's version and how updating it is going */
export interface UpdateStatus {
  version: string
  state: UpdateState
  /** The version being downloaded or ready to install */
  newVersion: string | null
  /** 0 to 100 while downloading */
  percent: number | null
  /** When it last finished checking, in milliseconds since 1970 */
  checkedAt: number | null
}

export const IpcChannels = {
  NetworkSearch: 'network:search',
  NetworkRequest: 'network:request',
  ChromecastDiscovery: 'chromecast:discovery',
  ChromecastDevices: 'chromecast:devices',
  ChromecastConnect: 'chromecast:connect',
  ChromecastSend: 'chromecast:send',
  ChromecastClose: 'chromecast:close',
  ChromecastMessage: 'chromecast:message',
  ChromecastClosed: 'chromecast:closed',
  SetupSave: 'setup:save',
  SetupGet: 'setup:get',
  DiscordSetNowPlaying: 'discord:set-now-playing',
  TaskbarSetPlayback: 'taskbar:set-playback',
  TaskbarCommand: 'taskbar:command',
  UpdatesGetStatus: 'updates:get-status',
  UpdatesStatus: 'updates:status',
  UpdatesCheck: 'updates:check',
  UpdatesInstall: 'updates:install',
} as const
