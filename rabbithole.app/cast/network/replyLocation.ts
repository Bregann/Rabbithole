/**
 * A reply's description URL, at the address the reply came from. Some devices advertise a stale address (Volumio's
 * upmpdcli keeps the one it had before DHCP moved it), but the one they answered from is always where they are.
 */
export function replyLocation(location: string, fromAddress: string): string {
  try {
    const url = new URL(location)

    if (fromAddress !== '' && url.hostname !== fromAddress) {
      url.hostname = fromAddress
    }

    return url.toString()
  } catch {
    return location
  }
}
