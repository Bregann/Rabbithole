import { avTransport } from '@/cast/upnp/avTransport'
import { createRecentDevices } from '@/cast/upnp/recentDevices'
import { CastDevice, CastDeviceKind } from '@/interfaces/cast/CastDevice'
import { CastProvider, CastProviderEvents, CastSessionEngine } from '@/interfaces/cast/CastProvider'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

/** What's needed to play on a device found by discovery */
export interface UpnpTarget {
  avTransportUrl: string
}

export interface FoundUpnpDevice<TTarget extends UpnpTarget> {
  device: CastDevice
  target: TTarget
}

interface UpnpProviderOptions<TTarget extends UpnpTarget> {
  kind: CastDeviceKind
  network: LocalNetwork | null
  /** Searches the network until stopped, reporting the devices each search found */
  discover: (_network: LocalNetwork, _onFound: (_found: FoundUpnpDevice<TTarget>[]) => void) => () => void
  createEngine: (_network: LocalNetwork, _target: TTarget, _onLost: () => void) => CastSessionEngine
}

/**
 * A casting protocol over UPnP (DLNA, Sonos). There's no session on the device: connecting checks the device
 * answers and hands over an engine that controls it; the session ends when the app disconnects or the device stops
 * answering. Devices stay known after the picker closes, so one chosen from it can still be connected.
 */
export function createUpnpProvider<TTarget extends UpnpTarget>(options: UpnpProviderOptions<TTarget>): CastProvider {
  const { kind, network } = options
  const targets = new Map<string, TTarget>()
  let events: CastProviderEvents | null = null
  let current: CastSessionEngine | null = null

  return {
    kind,
    isSupported: () => network !== null,
    watch: (newEvents) => {
      events = newEvents
      return () => {
        events = null
      }
    },
    startDiscovery: (onDevices) => {
      if (network === null) {
        return () => {}
      }

      // Each search only hears the devices that answered in time, so the list holds those seen in the last few
      const recent = createRecentDevices<FoundUpnpDevice<TTarget>>()

      return options.discover(network, (found) => {
        found.forEach(({ device, target }) => targets.set(device.id, target))
        onDevices(recent.update(found).map(({ device }) => device))
      })
    },
    connect: async (device) => {
      const target = targets.get(device.id)

      if (network === null || target === undefined) {
        throw new Error(`${device.name} isn't on the network`)
      }

      // Fails (and the manager reports it) when the device doesn't answer
      await avTransport(network, target.avTransportUrl).getTransportInfo()

      const engine = options.createEngine(network, target, () => {
        // Only the session still running: an old engine can lose its device after the user switched away
        if (current === engine) {
          current = null
          events?.onDisconnected()
        }
      })

      current = engine
      events?.onConnected(device, engine, false)
    },
    disconnect: async () => {
      // The player stops the device when it switches back to this one
      current = null
    },
  }
}
