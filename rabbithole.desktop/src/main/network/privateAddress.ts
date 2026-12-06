import { isIPv4 } from 'net'

/**
 * True for an address on a home network (RFC 1918 and link-local). The bridge only reaches these, so the page
 * can't use it to make requests anywhere else.
 */
export function isPrivateIPv4(address: string): boolean {
  if (!isIPv4(address)) {
    return false
  }

  const [a, b] = address.split('.').map(Number)
  return a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168) || (a === 169 && b === 254)
}

/** True when the URL is http(s) to a private IPv4 address, as SSDP locations and speaker control URLs are */
export function isLocalDeviceUrl(url: string): boolean {
  try {
    const parsed = new URL(url)
    return (parsed.protocol === 'http:' || parsed.protocol === 'https:') && isPrivateIPv4(parsed.hostname)
  } catch {
    return false
  }
}
