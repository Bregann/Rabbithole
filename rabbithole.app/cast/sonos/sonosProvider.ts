import { localNetwork } from '@/cast/network'
import { createSonosEngine, SonosCoordinator } from '@/cast/sonos/sonosEngine'
import { fetchSonosGroups } from '@/cast/sonos/sonosTopology'
import { repeatSearch } from '@/cast/upnp/ssdpDiscovery'
import { createUpnpProvider } from '@/cast/upnp/upnpProvider'

const ZONE_PLAYER = 'urn:schemas-upnp-org:device:ZonePlayer:1'

/**
 * Sonos speakers, listed by group as the Sonos app shows them: playing to a group plays in all its rooms. Any one
 * speaker knows the whole household's groups, so the first that answers is asked.
 */
export const sonosProvider = createUpnpProvider<SonosCoordinator>({
  kind: 'sonos',
  network: localNetwork,
  discover: (network, onFound) => repeatSearch(network, [ZONE_PLAYER], async (replies) => {
    const origins = [...new Set(replies.flatMap((reply) => {
      try {
        return [new URL(reply.location).origin]
      } catch {
        return []
      }
    }))]

    for (const origin of origins) {
      const groups = await fetchSonosGroups(network, origin)

      if (groups !== null) {
        onFound(groups.map((group) => ({
          device: { id: `sonos:${group.coordinatorId}`, kind: 'sonos', name: group.name, model: 'Sonos', hasScreen: false },
          target: { avTransportUrl: `${group.coordinatorOrigin}/MediaRenderer/AVTransport/Control`, playerId: group.coordinatorId },
        })))
        return
      }
    }

    onFound([])
  }),
  createEngine: (network, target, onLost) => createSonosEngine(network, target, onLost),
})
