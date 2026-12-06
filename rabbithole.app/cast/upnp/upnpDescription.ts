import { textOf, parseXml, XmlNode } from '@/cast/upnp/xml'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

export interface UpnpDescription {
  /** The root device's id, e.g. uuid:RINCON_000E58... */
  udn: string
  deviceType: string
  friendlyName: string
  manufacturer: string
  modelName: string
  /** Absolute control URLs by service type, from the root device and every embedded one */
  controlUrls: Record<string, string>
}

const flattenDevices = (device: XmlNode): XmlNode[] =>
  [device, ...(device?.deviceList?.device ?? []).flatMap(flattenDevices)]

/** Reads a device description (the LOCATION from SSDP). Null when it can't be fetched or isn't a UPnP device */
export async function fetchDescription(network: LocalNetwork, location: string): Promise<UpnpDescription | null> {
  try {
    const response = await network.request(location, { method: 'GET' })

    if (response.status !== 200) {
      return null
    }

    const root = parseXml(response.body)?.root
    const device = root?.device?.[0]

    if (device === undefined) {
      return null
    }

    // Control URLs are relative to URLBase when there is one, otherwise to the description's own address
    const base = textOf(root.URLBase) || location
    const controlUrls: Record<string, string> = {}

    for (const each of flattenDevices(device)) {
      for (const service of each?.serviceList?.service ?? []) {
        const type = textOf(service.serviceType)

        if (type !== '' && controlUrls[type] === undefined) {
          controlUrls[type] = new URL(textOf(service.controlURL), base).toString()
        }
      }
    }

    return {
      udn: textOf(device.UDN),
      deviceType: textOf(device.deviceType),
      friendlyName: textOf(device.friendlyName),
      manufacturer: textOf(device.manufacturer),
      modelName: textOf(device.modelName),
      controlUrls,
    }
  } catch {
    return null
  }
}
