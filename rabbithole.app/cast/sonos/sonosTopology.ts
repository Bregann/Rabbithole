import { parseXml, textOf, XmlNode } from '@/cast/upnp/xml'
import { soapAction, ZONE_GROUP_TOPOLOGY } from '@/cast/upnp/upnpSoap'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

export interface SonosGroup {
  /** The coordinator's player id (RINCON_...): the group is played through it */
  coordinatorId: string
  /** e.g. "Kitchen", or "Kitchen + 2" for a group of three rooms */
  name: string
  /** The coordinator's address, e.g. http://192.168.1.40:1400 */
  coordinatorOrigin: string
}

const SONOS_PORT_PATH = '/ZoneGroupTopology/Control'

/**
 * Reads the household's groups from any one speaker. Members marked Invisible are the parts of a bonded set
 * (a sub, surrounds, the second of a stereo pair), which aren't rooms of their own.
 */
export function parseZoneGroupState(xml: string): SonosGroup[] {
  const parsed = parseXml(xml)
  // Newer firmware wraps the groups in ZoneGroupState
  const groups: XmlNode[] = (parsed?.ZoneGroupState?.ZoneGroups ?? parsed?.ZoneGroups)?.ZoneGroup ?? []

  return groups.flatMap((group) => {
    const coordinatorId = String(group['@_Coordinator'] ?? '')
    const members: XmlNode[] = (group.ZoneGroupMember ?? []).filter((member: XmlNode) => member['@_Invisible'] !== '1')
    const coordinator = members.find((member) => member['@_UUID'] === coordinatorId)

    if (coordinator === undefined) {
      return []
    }

    let origin: string

    try {
      origin = new URL(String(coordinator['@_Location'])).origin
    } catch {
      return []
    }

    const others = members.length - 1
    const name = String(coordinator['@_ZoneName'] ?? 'Sonos')

    return [{ coordinatorId, name: others > 0 ? `${name} + ${others}` : name, coordinatorOrigin: origin }]
  })
}

/** The groups as one speaker (at `origin`) sees them. Null when it doesn't answer */
export async function fetchSonosGroups(network: LocalNetwork, origin: string): Promise<SonosGroup[] | null> {
  try {
    const reply = await soapAction(network, `${origin}${SONOS_PORT_PATH}`, ZONE_GROUP_TOPOLOGY, 'GetZoneGroupState', {})
    return parseZoneGroupState(textOf(reply.ZoneGroupState))
  } catch {
    return null
  }
}
