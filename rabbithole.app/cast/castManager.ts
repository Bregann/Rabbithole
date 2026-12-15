import { CastCancelledError } from '@/cast/castCancelledError'
import { createCastStateStore } from '@/cast/castStateStore'
import { castProviders } from '@/cast/providers'
import { sortCastDevices } from '@/cast/sortCastDevices'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { CastDevice } from '@/interfaces/cast/CastDevice'
import { CastManager } from '@/interfaces/cast/CastManager'
import { CastProvider, CastSessionEngine } from '@/interfaces/cast/CastProvider'
import { activeEngine } from '@/player/activeEngine'

/**
 * Finds speakers and runs the cast session over every protocol this platform has (cast/providers): one session at
 * a time, played through its engine in place of this device's own.
 */
// Only those this build can use (e.g. not Android's Cast SDK in an app built before it was added)
const providers: CastProvider[] = castProviders.filter((provider) => provider.isSupported())

const store = createCastStateStore({ available: providers.length > 0, devices: [], status: 'idle', device: null })
const devicesByProvider = new Map<CastProvider, CastDevice[]>()
let session: { provider: CastProvider, engine: CastSessionEngine | null } | null = null
let initialised = false
let discoveryUsers = 0
let stopDiscovery: (() => void) | null = null

const providerOf = (device: CastDevice) => providers.find((provider) => provider.kind === device.kind)

const endSession = () => {
  session?.engine?.dispose()
  session = null
  // Back to this device's speaker, paused
  activeEngine.reset()
  store.update({ status: 'idle', device: null })
}

const watch = (provider: CastProvider) => provider.watch({
  onConnecting: (device) => store.update({ status: 'connecting', device }),
  onConnected: (device, engine, resumed) => {
    session?.engine?.dispose()
    session = { provider, engine }
    store.update({ status: 'connected', device })
    activeEngine.set(engine, resumed ? 'adopt' : 'resume')
  },
  onDisconnected: () => {
    // Only a session that got going: switching speakers ends the old one while the new one is still starting
    if (session?.provider === provider && session.engine !== null) {
      endSession()
    }
  },
  onFailed: (device) => {
    if (session?.provider === provider) {
      endSession()
    }

    notificationHelper.error(device !== null ? `Couldn't connect to ${device.name}` : "Couldn't connect to the speaker")
  },
})

export const castManager: CastManager = {
  getState: store.get,
  subscribe: store.subscribe,
  init: () => {
    if (!initialised) {
      initialised = true
      providers.forEach(watch)
    }
  },
  startDiscovery: () => {
    discoveryUsers++

    if (discoveryUsers === 1) {
      const stops = providers.map((provider) => provider.startDiscovery((devices) => {
        devicesByProvider.set(provider, devices)
        store.update({ devices: sortCastDevices(providers.flatMap((each) => devicesByProvider.get(each) ?? [])) })
      }))
      stopDiscovery = () => stops.forEach((stop) => stop())
    }

    let stopped = false
    return () => {
      if (stopped) {
        return
      }

      stopped = true
      discoveryUsers--

      if (discoveryUsers === 0) {
        stopDiscovery?.()
        stopDiscovery = null
        devicesByProvider.clear()
        store.update({ devices: [] })
      }
    }
  },
  connect: (device) => {
    const provider = providerOf(device)
    const { status, device: current } = store.get()

    if (provider === undefined || (status !== 'idle' && current?.id === device.id)) {
      return
    }

    const start = async () => {
      if (session !== null) {
        await session.provider.disconnect()
        // The player stops the old device when the new one takes over; its engine stops listening now
        session.engine?.dispose()
      }

      session = { provider, engine: null }
      store.update({ status: 'connecting', device })
      await provider.connect(device)
    }

    start().catch((error: unknown) => {
      endSession()

      if (!(error instanceof CastCancelledError)) {
        notificationHelper.error(`Couldn't connect to ${device.name}`)
      }
    })
  },
  disconnect: () => {
    const provider = session?.provider

    if (provider === undefined) {
      return
    }

    provider.disconnect().catch(() => {}).finally(endSession)
  },
}
