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
} as const
