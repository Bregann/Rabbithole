import { escapeXml, parseXml, textOf } from '@/cast/upnp/xml'
import { LocalNetwork } from '@/interfaces/cast/LocalNetwork'

export const AV_TRANSPORT = 'urn:schemas-upnp-org:service:AVTransport:1'
export const ZONE_GROUP_TOPOLOGY = 'urn:schemas-upnp-org:service:ZoneGroupTopology:1'

/** A device refused an action; `code` is the UPnP error code (e.g. 701 transition not available) */
export class UpnpError extends Error {
  constructor(readonly action: string, readonly code: number | null) {
    super(`${action} failed${code !== null ? ` (UPnP ${code})` : ''}`)
  }
}

/**
 * Calls one UPnP action and returns the reply's out arguments as strings. Argument values are escaped here, so
 * pass them raw (including DIDL-Lite metadata, which is XML sent as text).
 */
export async function soapAction(
  network: LocalNetwork,
  controlUrl: string,
  serviceType: string,
  action: string,
  args: Record<string, string | number>,
): Promise<Record<string, string>> {
  const body = Object.entries(args).map(([name, value]) => `<${name}>${escapeXml(String(value))}</${name}>`).join('')
  const envelope =
    '<?xml version="1.0" encoding="utf-8"?>' +
    '<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/" s:encodingStyle="http://schemas.xmlsoap.org/soap/encoding/">' +
    `<s:Body><u:${action} xmlns:u="${serviceType}">${body}</u:${action}></s:Body></s:Envelope>`

  const response = await network.request(controlUrl, {
    method: 'POST',
    headers: { 'Content-Type': 'text/xml; charset="utf-8"', SOAPACTION: `"${serviceType}#${action}"` },
    body: envelope,
  })

  const parsed = response.body !== '' ? parseXml(response.body) : null
  const soapBody = parsed?.Envelope?.Body

  if (response.status !== 200) {
    const code = Number(textOf(soapBody?.Fault?.detail?.UPnPError?.errorCode))
    throw new UpnpError(action, Number.isFinite(code) && code > 0 ? code : null)
  }

  const reply = soapBody?.[`${action}Response`] ?? {}
  return Object.fromEntries(Object.entries(reply).filter(([name]) => !name.startsWith('@_')).map(([name, value]) => [name, textOf(value)]))
}
