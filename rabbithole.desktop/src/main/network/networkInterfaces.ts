import { networkInterfaces } from 'os'
import { isPrivateIPv4 } from './privateAddress'

/**
 * This PC's IPv4 addresses on home networks. Multicast goes out of each one: Windows otherwise picks a single
 * interface, often a virtual one (Hyper-V, WSL, a VPN) where no speaker can hear it.
 */
export function localIPv4Addresses(): string[] {
  return Object.values(networkInterfaces())
    .flatMap((addresses) => addresses ?? [])
    .filter((address) => address.family === 'IPv4' && !address.internal && isPrivateIPv4(address.address))
    .map((address) => address.address)
}
