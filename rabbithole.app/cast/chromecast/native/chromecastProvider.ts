import { createChromecastEngine } from '@/cast/chromecast/chromecastEngine'
import { createNativeMediaClient } from '@/cast/chromecast/native/nativeMediaClient'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastProvider } from '@/interfaces/cast/CastProvider'
import { castScan } from '@/modules/cast-scan'
import { NativeModules } from 'react-native'
import CastContext, { CastSession, Device } from 'react-native-google-cast'

const ID_PREFIX = 'chromecast:'

const toCastDevice = (device: Device): CastDevice => ({
  id: `${ID_PREFIX}${device.deviceId}`,
  kind: 'chromecast',
  name: device.friendlyName,
  model: device.modelName || null,
  hasScreen: device.capabilities.includes('VideoOut'),
})

/** Chromecast and Google Cast speakers, through the Google Cast SDK (Android) */
export const chromecastProvider: CastProvider = {
  kind: 'chromecast',
  // The Cast SDK's native modules are only there in a build made after react-native-google-cast was added
  isSupported: () => NativeModules.RNGCSessionManager != null && NativeModules.RNGCDiscoveryManager != null,
  watch: (events) => {
    const sessionManager = CastContext.getSessionManager()
    let pending: CastDevice | null = null

    const connected = async (session: CastSession, resumed: boolean) => {
      const device = await session.getCastDevice()
      const castDevice = device !== null ? toCastDevice(device) : pending

      if (castDevice !== null) {
        events.onConnected(castDevice, createChromecastEngine(createNativeMediaClient(session.getClient())), resumed)
      }
    }

    const subscriptions = [
      sessionManager.onSessionStarted((session) => void connected(session, false)),
      sessionManager.onSessionResumed((session) => void connected(session, true)),
      sessionManager.onSessionStartFailed(() => events.onFailed(pending)),
      sessionManager.onSessionEnded(() => events.onDisconnected()),
    ]

    // A session can outlive the app (the speaker keeps playing); pick it up again
    sessionManager.getCurrentCastSession()
      .then((session) => (session !== null ? connected(session, true) : undefined))
      .catch(() => {})

    return () => subscriptions.forEach((subscription) => subscription.remove())
  },
  startDiscovery: (onDevices) => {
    const discoveryManager = CastContext.getDiscoveryManager()
    const subscription = discoveryManager.onDevicesUpdated((devices) => onDevices(devices.map(toCastDevice)))

    // The library's startDiscovery does nothing on Android; this makes Android actually look (see CastScanModule)
    castScan?.start().catch(() => {})
    discoveryManager.startDiscovery()
      .then(() => discoveryManager.getDevices())
      .then((devices) => onDevices(devices.map(toCastDevice)))
      .catch(() => {})

    return () => {
      subscription.remove()
      castScan?.stop().catch(() => {})
      discoveryManager.stopDiscovery().catch(() => {})
    }
  },
  connect: async (device) => {
    const started = await CastContext.getSessionManager().startSession(device.id.slice(ID_PREFIX.length))

    if (!started) {
      throw new Error(`Couldn't start a session on ${device.name}`)
    }
  },
  // Stop the receiver too, so the speaker doesn't sit on a paused song
  disconnect: () => CastContext.getSessionManager().endCurrentSession(true),
}
