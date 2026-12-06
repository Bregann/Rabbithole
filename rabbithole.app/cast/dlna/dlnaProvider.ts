import { createDlnaEngine } from '@/cast/dlna/dlnaEngine'
import { localNetwork } from '@/cast/network'
import { repeatSearch } from '@/cast/upnp/ssdpDiscovery'
import { fetchDescription, UpnpDescription } from '@/cast/upnp/upnpDescription'
import { createUpnpProvider, FoundUpnpDevice, UpnpTarget } from '@/cast/upnp/upnpProvider'
import { AV_TRANSPORT } from '@/cast/upnp/upnpSoap'

const MEDIA_RENDERER = 'urn:schemas-upnp-org:device:MediaRenderer:1'
const SCREEN_PATTERN = /tv|television|bravia|webos|tizen|android ?tv|roku|fire ?tv/i

const toFound = (description: UpnpDescription): FoundUpnpDevice<UpnpTarget> | null => {
  const avTransportUrl = description.controlUrls[AV_TRANSPORT]

  // Sonos speakers are renderers too, but they're listed (as groups) by the Sonos provider
  if (avTransportUrl === undefined || description.udn === '' || /sonos/i.test(description.manufacturer)) {
    return null
  }

  const model = description.modelName || null

  return {
    device: {
      id: `dlna:${description.udn}`,
      kind: 'dlna',
      name: description.friendlyName || model || 'Speaker',
      model,
      hasScreen: SCREEN_PATTERN.test(`${description.deviceType} ${description.modelName} ${description.friendlyName}`),
    },
    target: { avTransportUrl },
  }
}

/** DLNA / UPnP renderers: TVs, AV receivers, network streamers */
export const dlnaProvider = createUpnpProvider<UpnpTarget>({
  kind: 'dlna',
  network: localNetwork,
  discover: (network, onFound) => {
    // A description doesn't change while the picker is open, so each is read once
    const descriptions = new Map<string, Promise<UpnpDescription | null>>()

    return repeatSearch(network, [MEDIA_RENDERER], async (replies) => {
      const locations = [...new Set(replies.map((reply) => reply.location))]

      for (const location of locations) {
        if (!descriptions.has(location)) {
          descriptions.set(location, fetchDescription(network, location))
        }
      }

      const found = await Promise.all(locations.map((location) => descriptions.get(location)!))
      const devices = found.flatMap((description) => (description !== null ? [toFound(description)] : []))
        .filter((each): each is FoundUpnpDevice<UpnpTarget> => each !== null)

      onFound([...new Map(devices.map((each) => [each.device.id, each])).values()])
    })
  },
  createEngine: (network, target, onLost) => createDlnaEngine(network, target.avTransportUrl, onLost),
})
