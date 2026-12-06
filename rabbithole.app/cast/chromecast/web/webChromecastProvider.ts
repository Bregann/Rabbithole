import { CastCancelledError } from '@/cast/castCancelledError'
import { createChromecastEngine } from '@/cast/chromecast/chromecastEngine'
import { canUseCastSenderSdk, CastSenderSdk, ChromeCastSession, loadCastSenderSdk } from '@/cast/chromecast/web/castSenderSdk'
import { createWebMediaClient } from '@/cast/chromecast/web/webMediaClient'
import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastProvider, CastProviderEvents } from '@/interfaces/cast/CastProvider'

/** Google's Default Media Receiver, the same app Android and the desktop app cast to */
const RECEIVER_APP_ID = 'CC1AD845'

/** Chrome lists the devices in its own dialog, so the picker has one entry that opens it */
const CHOOSE_IN_CHROME: CastDevice = {
  id: 'chromecast:chrome',
  kind: 'chromecast',
  name: 'Chromecast',
  model: 'Choose a device in Chrome',
  hasScreen: false,
}

const deviceOf = (session: ChromeCastSession): CastDevice => {
  const device = session.getCastDevice()
  return {
    id: CHOOSE_IN_CHROME.id,
    kind: 'chromecast',
    name: device.friendlyName,
    model: null,
    hasScreen: device.capabilities?.includes('video_out') ?? false,
  }
}

/** Chromecast from Chrome, through Google's Cast sender SDK (loaded when casting starts up) */
export const webChromecastProvider: CastProvider = (() => {
  let sdk: Promise<CastSenderSdk | null> | null = null
  let connected: ChromeCastSession | null = null

  const loadSdk = () => {
    sdk ??= loadCastSenderSdk(RECEIVER_APP_ID)
    return sdk
  }

  const onSession = (loaded: CastSenderSdk, events: CastProviderEvents, resumed: boolean) => {
    const session = loaded.context.getCurrentSession()

    if (session === null || session === connected) {
      return
    }

    connected = session
    events.onConnected(deviceOf(session), createChromecastEngine(createWebMediaClient(loaded, session)), resumed)
  }

  return {
    kind: 'chromecast',
    isSupported: () => desktopBridge === null && canUseCastSenderSdk(),
    watch: (events) => {
      let watching = true

      void loadSdk().then((loaded) => {
        if (loaded === null || !watching) {
          return
        }

        const { SessionState, CastContextEventType } = loaded.framework

        loaded.context.addEventListener(CastContextEventType.SESSION_STATE_CHANGED, ({ sessionState }) => {
          if (!watching) {
            return
          }

          if (sessionState === SessionState.SESSION_STARTED) {
            onSession(loaded, events, false)
          } else if (sessionState === SessionState.SESSION_RESUMED) {
            onSession(loaded, events, true)
          } else if (sessionState === SessionState.SESSION_ENDED) {
            connected = null
            events.onDisconnected()
          }
        })

        // Chrome joins a session this site started before the page was reloaded
        onSession(loaded, events, true)
      })

      return () => {
        watching = false
      }
    },
    startDiscovery: (onDevices) => {
      let discovering = true

      void loadSdk().then((loaded) => {
        if (loaded === null || !discovering) {
          return
        }

        const { CastState, CastContextEventType } = loaded.framework
        const report = () => {
          if (discovering) {
            onDevices(loaded.context.getCastState() === CastState.NO_DEVICES_AVAILABLE ? [] : [CHOOSE_IN_CHROME])
          }
        }

        loaded.context.addEventListener(CastContextEventType.CAST_STATE_CHANGED, report)
        report()
      })

      return () => {
        discovering = false
      }
    },
    connect: async () => {
      const loaded = await loadSdk()

      if (loaded === null) {
        throw new Error("Chrome's casting isn't available")
      }

      // Opens Chrome's device dialog; the session's start is reported through watch
      try {
        const error = await loaded.context.requestSession()

        if (error !== undefined && error !== null) {
          throw error
        }
      } catch (error) {
        throw error === loaded.chrome.ErrorCode.CANCEL ? new CastCancelledError() : error
      }
    },
    disconnect: async () => {
      const loaded = await loadSdk()
      connected = null
      // Stop the receiver too, so the speaker doesn't sit on a paused song
      loaded?.context.endCurrentSession(true)
    },
  }
})()
