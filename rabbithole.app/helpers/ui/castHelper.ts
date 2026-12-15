import type { IconName } from '@/components/common/Icon'
import type { CastDevice, CastDeviceKind } from '@/interfaces/cast/CastDevice'

export const castDeviceIcon = (device: CastDevice): IconName => (device.hasScreen ? 'tv' : 'speaker')

const kindNames: Record<CastDeviceKind, string> = {
  chromecast: 'Chromecast',
  sonos: 'Sonos',
  dlna: 'DLNA',
}

/**
 * The line under a device's name in the picker: how it's played to and what it is, e.g. "Chromecast · Google Nest Mini",
 * so two devices with similar names (or one TV found over two protocols) can be told apart
 */
export const castDeviceDetail = (device: CastDevice, connecting: boolean): string => {
  if (connecting) {
    return 'Connecting…'
  }

  const kind = kindNames[device.kind]
  const model = device.model !== null && device.model.toLowerCase() !== kind.toLowerCase() ? device.model : null
  return model !== null ? `${kind} · ${model}` : kind
}

/** What the picker says under the list while it keeps searching */
export const castSearchingLabel = (found: number): string =>
  found === 0 ? 'Looking for speakers and TVs on your network…' : 'Still looking for more on your network…'
