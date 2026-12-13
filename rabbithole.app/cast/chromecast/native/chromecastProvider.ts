import { createChromecastEngine } from '@/cast/chromecast/chromecastEngine'
import { createNativeMediaClient } from '@/cast/chromecast/native/nativeMediaClient'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastProvider } from '@/interfaces/cast/CastProvider'
import { castScan, CastRouteDevice } from '@/modules/cast-scan'
import { NativeModules } from 'react-native'
import CastContext, { CastSession, Device } from 'react-native-google-cast'

const ID_PREFIX = 'chromecast:'

/** The MediaRouter route of each device found, which is what starts a cast on it */
const routeIds = new Map<string, string>()

/** The device being connected to, for when the session can't say which device it's on */
let pending: CastDevice | null = null

const fromRoute = (device: CastRouteDevice): CastDevice => ({
  // The same id the session reports (fromSession), so the device sheet can tell which one is playing
  id: `${ID_PREFIX}${device.deviceId ?? device.routeId}`,
  kind: 'chromecast',
  name: device.name,
  model: device.model,
  hasScreen: device.hasScreen,
})

const fromSession = (device: Device): CastDevice => ({
  id: `${ID_PREFIX}${device.deviceId}`,
  kind: 'chromecast',
  name: device.friendlyName,
  model: device.modelName || null,
  hasScreen: device.capabilities.includes('VideoOut'),
})

const toCastDevices = (devices: CastRouteDevice[]) => {
  routeIds.clear()

  return devices.map((device) => {
    const castDevice = fromRoute(device)
    routeIds.set(castDevice.id, device.routeId)
    return castDevice
  })
}

/**
 * Chromecast and Google Cast speakers (Android). Devices are found and selected through the cast-scan module,
 * because react-native-google-cast's device list misses some; sessions and playback go through the Google Cast SDK
 */
export const chromecastProvider: CastProvider = {
  kind: 'chromecast',
  // Both native sides are only there in a build made after they were added
  isSupported: () => NativeModules.RNGCSessionManager != null && typeof castScan?.select === 'function',
  watch: (events) => {
    const sessionManager = CastContext.getSessionManager()

    const connected = async (session: CastSession, resumed: boolean) => {
      const device = await session.getCastDevice()
      const castDevice = device !== null ? fromSession(device) : pending
      pending = null

      if (castDevice !== null) {
        events.onConnected(castDevice, createChromecastEngine(createNativeMediaClient(session.getClient())), resumed)
      }
    }

    const subscriptions = [
      sessionManager.onSessionStarted((session) => void connected(session, false)),
      sessionManager.onSessionResumed((session) => void connected(session, true)),
      sessionManager.onSessionStartFailed(() => {
        events.onFailed(pending)
        pending = null
      }),
      sessionManager.onSessionEnded(() => events.onDisconnected()),
    ]

    // A session can outlive the app (the speaker keeps playing); pick it up again
    sessionManager.getCurrentCastSession()
      .then((session) => (session !== null ? connected(session, true) : undefined))
      .catch(() => {})

    return () => subscriptions.forEach((subscription) => subscription.remove())
  },
  startDiscovery: (onDevices) => {
    const scan = castScan

    if (scan === null) {
      return () => {}
    }

    const subscription = scan.addListener('onDevicesChanged', ({ devices }) => onDevices(toCastDevices(devices)))

    scan.start()
      .then(() => scan.getDevices())
      .then((devices) => onDevices(toCastDevices(devices)))
      .catch(() => {})

    return () => {
      subscription.remove()
      scan.stop().catch(() => {})
    }
  },
  connect: async (device) => {
    const routeId = routeIds.get(device.id)
    pending = device

    if (castScan === null || routeId === undefined || !(await castScan.select(routeId))) {
      pending = null
      throw new Error(`${device.name} isn't there any more`)
    }
  },
  // Stop the receiver too, so the speaker doesn't sit on a paused song
  disconnect: () => CastContext.getSessionManager().endCurrentSession(true),
}
