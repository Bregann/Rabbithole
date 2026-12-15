import { contextBridge, ipcRenderer, IpcRendererEvent } from 'electron'
import type {
  CastMessage, ChromecastDevice, DiscordNowPlaying, LocalNetworkRequest, LocalNetworkResponse, SsdpResponse, TaskbarCommand, TaskbarPlayback, UpdateStatus,
} from '../shared/bridgeTypes'

// A sandboxed preload can only require 'electron', so the channel names are written out here (see IpcChannels)

const listen = <T extends unknown[]>(channel: string, listener: (..._args: T) => void) => {
  const handler = (_event: IpcRendererEvent, ...args: unknown[]) => listener(...(args as T))
  ipcRenderer.on(channel, handler)
  return () => {
    ipcRenderer.removeListener(channel, handler)
  }
}

/**
 * Exposed to the web app as window.rabbitholeDesktop: what a web page can't do itself, to play to speakers on the
 * home network, show what's playing on Discord and update the app. The main process only answers the configured server's own pages.
 */
contextBridge.exposeInMainWorld('rabbitholeDesktop', {
  localNetwork: {
    search: (searchTargets: string[], timeoutMs: number): Promise<SsdpResponse[]> =>
      ipcRenderer.invoke('network:search', searchTargets, timeoutMs),
    request: (url: string, request: LocalNetworkRequest): Promise<LocalNetworkResponse> =>
      ipcRenderer.invoke('network:request', url, request),
  },
  chromecast: {
    startDiscovery: (onDevices: (_devices: ChromecastDevice[]) => void) => {
      const stopListening = listen<[ChromecastDevice[]]>('chromecast:devices', onDevices)
      void ipcRenderer.invoke('chromecast:discovery', true)

      return () => {
        stopListening()
        void ipcRenderer.invoke('chromecast:discovery', false)
      }
    },
    connect: (host: string, port: number): Promise<string> => ipcRenderer.invoke('chromecast:connect', host, port),
    send: (connectionId: string, message: CastMessage): Promise<void> => ipcRenderer.invoke('chromecast:send', connectionId, message),
    close: (connectionId: string): Promise<void> => ipcRenderer.invoke('chromecast:close', connectionId),
    onMessage: (connectionId: string, listener: (_message: CastMessage) => void) =>
      listen<[string, CastMessage]>('chromecast:message', (id, message) => {
        if (id === connectionId) {
          listener(message)
        }
      }),
    onClosed: (connectionId: string, listener: () => void) =>
      listen<[string]>('chromecast:closed', (id) => {
        if (id === connectionId) {
          listener()
        }
      }),
  },
  discord: {
    /** Null clientId stops showing anything; null nowPlaying clears the song but stays connected */
    setNowPlaying: (clientId: string | null, nowPlaying: DiscordNowPlaying | null): Promise<void> =>
      ipcRenderer.invoke('discord:set-now-playing', clientId, nowPlaying),
  },
  taskbar: {
    /** Null hides the buttons */
    setPlayback: (playback: TaskbarPlayback | null): Promise<void> => ipcRenderer.invoke('taskbar:set-playback', playback),
    onCommand: (listener: (_command: TaskbarCommand) => void) => listen<[TaskbarCommand]>('taskbar:command', listener),
  },
  updates: {
    /** Also starts sending onStatus the changes */
    getStatus: (): Promise<UpdateStatus> => ipcRenderer.invoke('updates:get-status'),
    onStatus: (listener: (_status: UpdateStatus) => void) => listen<[UpdateStatus]>('updates:status', listener),
    check: (): Promise<void> => ipcRenderer.invoke('updates:check'),
    /** Closes the app, installs the downloaded update and opens it again */
    install: (): Promise<void> => ipcRenderer.invoke('updates:install'),
  },
})
