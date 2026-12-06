import { CastChannel, CONNECTION_NAMESPACE, createCastChannel, RECEIVER_NAMESPACE } from '@/cast/chromecast/desktop/castChannel'
import { createProtocolMediaClient } from '@/cast/chromecast/desktop/protocolMediaClient'
import { createChromecastEngine } from '@/cast/chromecast/chromecastEngine'
import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastProvider, CastProviderEvents } from '@/interfaces/cast/CastProvider'
import { DesktopChromecastDevice } from '@/interfaces/desktop/DesktopBridge'

const ID_PREFIX = 'chromecast:'
/** Google's Default Media Receiver, the same app the Android app casts to */
const RECEIVER_APP_ID = 'CC1AD845'
const LAUNCH_TIMEOUT_MS = 20000

interface ReceiverApplication {
  appId?: string
  sessionId?: string
  transportId?: string
}

const applicationsOf = (data: Record<string, unknown>) =>
  ((data.status as { applications?: ReceiverApplication[] } | undefined)?.applications ?? [])

const toCastDevice = (device: DesktopChromecastDevice): CastDevice => ({
  id: `${ID_PREFIX}${device.id}`,
  kind: 'chromecast',
  name: device.name,
  model: device.model,
  hasScreen: device.hasScreen,
})

/**
 * Chromecast from the desktop app: its main process finds devices and holds the connection; this speaks the Cast
 * protocol over it. Launches the Default Media Receiver, joins it, and plays through the shared Chromecast engine.
 */
export const desktopChromecastProvider: CastProvider = (() => {
  const chromecast = desktopBridge?.chromecast ?? null
  const known = new Map<string, DesktopChromecastDevice>()
  let events: CastProviderEvents | null = null
  let session: { channel: CastChannel, sessionId: string } | null = null

  const end = (ended: CastChannel) => {
    if (session?.channel === ended) {
      session = null
      void ended.close()
      events?.onDisconnected()
    }
  }

  return {
    kind: 'chromecast',
    isSupported: () => chromecast !== null,
    watch: (newEvents) => {
      events = newEvents
      return () => {
        events = null
      }
    },
    startDiscovery: (onDevices) => {
      if (chromecast === null) {
        return () => {}
      }

      return chromecast.startDiscovery((devices) => {
        devices.forEach((device) => known.set(`${ID_PREFIX}${device.id}`, device))
        onDevices(devices.map(toCastDevice))
      })
    },
    connect: async (device) => {
      const found = known.get(device.id)

      if (chromecast === null || found === undefined) {
        throw new Error(`${device.name} isn't on the network`)
      }

      const channel = createCastChannel(chromecast, await chromecast.connect(found.host, found.port))

      try {
        // The reply can come before the receiver app is up; then its status follows once it is
        const isReady = (data: Record<string, unknown>) =>
          applicationsOf(data).some((app) => app.appId === RECEIVER_APP_ID && app.transportId !== undefined)
        const ready = channel.waitFor(RECEIVER_NAMESPACE, isReady, LAUNCH_TIMEOUT_MS)
        const launched = await channel.request('receiver-0', RECEIVER_NAMESPACE, { type: 'LAUNCH', appId: RECEIVER_APP_ID })
        const app = applicationsOf(isReady(launched) ? launched : await ready).find((each) => each.appId === RECEIVER_APP_ID)!
        ready.catch(() => {})

        await channel.send(app.transportId!, CONNECTION_NAMESPACE, { type: 'CONNECT' })
        session = { channel, sessionId: app.sessionId ?? '' }

        // Ended from elsewhere: another phone took the speaker over, or it was switched off
        channel.onClosed(() => end(channel))
        channel.onMessage(RECEIVER_NAMESPACE, (data) => {
          if (data.type === 'RECEIVER_STATUS' && !applicationsOf(data).some((each) => each.sessionId === session?.sessionId)) {
            end(channel)
          }
        })
        channel.onMessage(CONNECTION_NAMESPACE, (data, sourceId) => {
          if (data.type === 'CLOSE' && sourceId === app.transportId) {
            end(channel)
          }
        })

        events?.onConnected(device, createChromecastEngine(createProtocolMediaClient(channel, app.transportId!)), false)
      } catch (error) {
        void channel.close()
        throw error
      }
    },
    disconnect: async () => {
      const ending = session

      if (ending === null) {
        return
      }

      session = null

      // Stop the receiver too, so the speaker doesn't sit on a paused song
      await ending.channel.request('receiver-0', RECEIVER_NAMESPACE, { type: 'STOP', sessionId: ending.sessionId }).catch(() => {})
      await ending.channel.close()
    },
  }
})()
