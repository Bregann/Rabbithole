import { ipcMain, WebContents } from 'electron'
import { randomUUID } from 'crypto'
import { CastMessage, IpcChannels } from '../../shared/bridgeTypes'
import { CastConnection, openCastConnection } from '../chromecast/castConnection'
import { startChromecastDiscovery } from '../chromecast/chromecastDiscovery'
import { isPrivateIPv4 } from '../network/privateAddress'
import { assertTrustedSender } from './trustedSender'

/** What one window has open: its discovery and its connections, closed when its page goes away */
interface WindowCasting {
  stopDiscovery: (() => void) | null
  connections: Map<string, CastConnection>
}

const windows = new Map<WebContents, WindowCasting>()

const castingOf = (contents: WebContents): WindowCasting => {
  let casting = windows.get(contents)

  if (casting === undefined) {
    const created: WindowCasting = { stopDiscovery: null, connections: new Map() }
    windows.set(contents, created)

    const closeAll = () => {
      created.stopDiscovery?.()
      created.stopDiscovery = null
      created.connections.forEach((connection) => connection.close())
      created.connections.clear()
    }

    // A reload starts the page over, so whatever it had open is no longer anyone's
    contents.on('did-navigate', closeAll)
    contents.once('destroyed', () => {
      closeAll()
      windows.delete(contents)
    })

    casting = created
  }

  return casting
}

const sendTo = (contents: WebContents, channel: string, ...args: unknown[]) => {
  if (!contents.isDestroyed()) {
    contents.send(channel, ...args)
  }
}

/** Chromecast for the page: discovery and raw Cast protocol connections (the page speaks the protocol) */
export function registerChromecastIpc() {
  ipcMain.handle(IpcChannels.ChromecastDiscovery, (event, start: unknown) => {
    assertTrustedSender(event)
    const casting = castingOf(event.sender)
    casting.stopDiscovery?.()
    casting.stopDiscovery = start === true
      ? startChromecastDiscovery((devices) => sendTo(event.sender, IpcChannels.ChromecastDevices, devices))
      : null
  })

  ipcMain.handle(IpcChannels.ChromecastConnect, async (event, host: unknown, port: unknown) => {
    assertTrustedSender(event)

    if (typeof host !== 'string' || !isPrivateIPv4(host)) {
      throw new Error('Only devices on the home network can be reached')
    }

    const casting = castingOf(event.sender)
    const connectionId = randomUUID()
    const connection = await openCastConnection(
      host,
      Number(port) || 8009,
      (message) => sendTo(event.sender, IpcChannels.ChromecastMessage, connectionId, message),
      () => {
        casting.connections.delete(connectionId)
        sendTo(event.sender, IpcChannels.ChromecastClosed, connectionId)
      },
    )

    casting.connections.set(connectionId, connection)
    return connectionId
  })

  ipcMain.handle(IpcChannels.ChromecastSend, (event, connectionId: unknown, message: unknown) => {
    assertTrustedSender(event)
    const connection = castingOf(event.sender).connections.get(String(connectionId))

    if (connection === undefined) {
      throw new Error('The speaker is no longer connected')
    }

    connection.send(message as CastMessage)
  })

  ipcMain.handle(IpcChannels.ChromecastClose, (event, connectionId: unknown) => {
    assertTrustedSender(event)
    castingOf(event.sender).connections.get(String(connectionId))?.close()
  })
}
