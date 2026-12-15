import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

/** A Chromecast found by the desktop app's mDNS search */
export interface DesktopChromecastDevice {
  id: string
  name: string
  model: string | null
  host: string
  port: number
  hasScreen: boolean
}

/** One Cast protocol message; `data` is the JSON payload */
export interface CastProtocolMessage {
  sourceId: string
  destinationId: string
  namespace: string
  data: Record<string, unknown>
}

/** Raw Cast protocol connections, opened by the desktop app's main process; the page speaks the protocol */
export interface DesktopChromecast {
  startDiscovery: (_onDevices: (_devices: DesktopChromecastDevice[]) => void) => () => void
  /** Resolves with the connection's id */
  connect: (_host: string, _port: number) => Promise<string>
  send: (_connectionId: string, _message: CastProtocolMessage) => Promise<void>
  close: (_connectionId: string) => Promise<void>
  onMessage: (_connectionId: string, _listener: (_message: CastProtocolMessage) => void) => () => void
  onClosed: (_connectionId: string, _listener: () => void) => () => void
}

/** The song playing, for Discord to show. Times are milliseconds since 1970 */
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

/** Discord Rich Presence through the Discord app on the computer, which the desktop app's main process talks to */
export interface DesktopDiscord {
  /** Null clientId stops showing anything; null nowPlaying clears the song but stays connected */
  setNowPlaying: (_clientId: string | null, _nowPlaying: DiscordNowPlaying | null) => Promise<void>
}

/** What the taskbar's thumbnail buttons show: previous, play or pause, next */
export interface TaskbarPlayback {
  /** False hides the buttons: nothing to control */
  hasSong: boolean
  isPlaying: boolean
  canGoPrevious: boolean
  canGoNext: boolean
}

/** A taskbar thumbnail button the user pressed */
export type TaskbarCommand = 'previous' | 'togglePlay' | 'next'

/** Play controls on the window's thumbnail in the Windows taskbar */
export interface DesktopTaskbar {
  /** Null hides the buttons */
  setPlayback: (_playback: TaskbarPlayback | null) => Promise<void>
  /** Returns the function that stops listening */
  onCommand: (_listener: (_command: TaskbarCommand) => void) => () => void
}

/**
 * Where updating the desktop app has got to. unavailable: a copy run from the source, which can't update itself.
 * ready: the new version is downloaded and installs when the app restarts
 */
export type DesktopUpdateState = 'unavailable' | 'idle' | 'checking' | 'upToDate' | 'downloading' | 'ready' | 'failed'

/** The desktop app's version and how updating it is going */
export interface DesktopUpdateStatus {
  version: string
  state: DesktopUpdateState
  /** The version being downloaded or ready to install */
  newVersion: string | null
  /** 0 to 100 while downloading */
  percent: number | null
  /** When it last finished checking, in milliseconds since 1970 */
  checkedAt: number | null
}

/** The desktop app updates itself from GitHub Releases; the page shows how that's going and can start it */
export interface DesktopUpdates {
  /** Also starts sending onStatus the changes */
  getStatus: () => Promise<DesktopUpdateStatus>
  /** Returns the function that stops listening */
  onStatus: (_listener: (_status: DesktopUpdateStatus) => void) => () => void
  check: () => Promise<void>
  /** Closes the app, installs the downloaded update and opens it again */
  install: () => Promise<void>
}

/**
 * What the desktop app (rabbithole.desktop) adds to the web app as window.rabbitholeDesktop: the network access
 * a web page doesn't have, so it can play to speakers and show what's playing on Discord. Its preload defines the same shapes (src/shared/bridgeTypes.ts);
 * change both together.
 */
export interface DesktopBridge {
  localNetwork: LocalNetwork
  chromecast: DesktopChromecast
  /** Missing in desktop builds from before Discord support */
  discord?: DesktopDiscord
  /** Missing in desktop builds from before the taskbar controls */
  taskbar?: DesktopTaskbar
  /** Missing in desktop builds from before the version and updates in Settings */
  updates?: DesktopUpdates
}
