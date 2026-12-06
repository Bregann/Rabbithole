import { createSocket, Socket } from 'dgram'
import { SsdpResponse } from '../../shared/bridgeTypes'
import { localIPv4Addresses } from './networkInterfaces'

const SSDP_ADDRESS = '239.255.255.250'
const SSDP_PORT = 1900
const MAX_TIMEOUT_MS = 10000

const searchMessage = (target: string) => Buffer.from(
  `M-SEARCH * HTTP/1.1\r\nHOST: ${SSDP_ADDRESS}:${SSDP_PORT}\r\nMAN: "ssdp:discover"\r\nMX: 2\r\nST: ${target}\r\n\r\n`,
)

/**
 * The description URL at the address the reply came from. Some devices advertise a stale address (Volumio's
 * upmpdcli keeps the one it had before DHCP moved it), but the one they answered from is always where they are.
 */
const atSender = (location: string, fromAddress: string) => {
  try {
    const url = new URL(location)
    url.hostname = fromAddress
    return url.toString()
  } catch {
    return location
  }
}

const parseReply = (message: Buffer, fromAddress: string): SsdpResponse | null => {
  const headers: Record<string, string> = {}

  for (const line of message.toString('utf8').split('\r\n').slice(1)) {
    const colon = line.indexOf(':')

    if (colon > 0) {
      headers[line.slice(0, colon).trim().toLowerCase()] = line.slice(colon + 1).trim()
    }
  }

  return headers.location !== undefined
    ? { location: atSender(headers.location, fromAddress), st: headers.st ?? '', usn: headers.usn ?? '', server: headers.server ?? '' }
    : null
}

const openSocket = (address: string) => new Promise<Socket>((resolve, reject) => {
  const socket = createSocket({ type: 'udp4', reuseAddr: true })
  socket.once('error', reject)
  socket.bind(0, address, () => {
    socket.setMulticastInterface(address)
    socket.setMulticastTTL(4)
    resolve(socket)
  })
})

/** Sends an SSDP M-SEARCH for each target from every home network interface and collects replies until the timeout */
export async function ssdpSearch(targets: string[], timeoutMs: number): Promise<SsdpResponse[]> {
  const replies = new Map<string, SsdpResponse>()
  const sockets = (await Promise.allSettled(localIPv4Addresses().map(openSocket)))
    .flatMap((result) => (result.status === 'fulfilled' ? [result.value] : []))

  for (const socket of sockets) {
    socket.on('message', (message, sender) => {
      const reply = parseReply(message, sender.address)

      if (reply !== null) {
        replies.set(reply.usn || reply.location, reply)
      }
    })

    // Twice, as UDP can drop one
    for (const target of targets) {
      const message = searchMessage(target)
      socket.send(message, SSDP_PORT, SSDP_ADDRESS)
      setTimeout(() => socket.send(message, SSDP_PORT, SSDP_ADDRESS, () => {}), 300)
    }
  }

  await new Promise((resolve) => setTimeout(resolve, Math.min(Math.max(timeoutMs, 500), MAX_TIMEOUT_MS)))
  sockets.forEach((socket) => socket.close())
  return [...replies.values()]
}
