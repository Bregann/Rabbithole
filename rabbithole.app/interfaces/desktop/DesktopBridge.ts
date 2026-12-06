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

/**
 * What the desktop app (rabbithole.desktop) adds to the web app as window.rabbitholeDesktop: the network access
 * a web page doesn't have, so it can play to speakers. Its preload defines the same shapes (src/shared/bridgeTypes.ts);
 * change both together.
 */
export interface DesktopBridge {
  localNetwork: LocalNetwork
  chromecast: DesktopChromecast
}
