import { connect } from 'tls'
import { CastMessage } from '../../shared/bridgeTypes'
import { decodeCastMessage, encodeCastMessage } from './castMessageCodec'

const CONNECTION_NAMESPACE = 'urn:x-cast:com.google.cast.tp.connection'
const HEARTBEAT_NAMESPACE = 'urn:x-cast:com.google.cast.tp.heartbeat'
const HEARTBEAT_INTERVAL_MS = 5000
const CONNECT_TIMEOUT_MS = 5000
/** The receiver closes a connection that misses its pings; so does this, after the same few */
const MISSED_PONGS_ALLOWED = 3

export interface CastConnection {
  send: (_message: CastMessage) => void
  close: () => void
}

/**
 * A TLS connection to a Chromecast (port 8009). Messages are length-prefixed CastMessages. This side keeps the
 * connection alive (the platform's virtual connection and heartbeat); everything else is the page's to say.
 * Chromecasts use self-signed certificates, so the certificate isn't checked.
 */
export function openCastConnection(
  host: string,
  port: number,
  onMessage: (_message: CastMessage) => void,
  onClosed: () => void,
): Promise<CastConnection> {
  return new Promise((resolve, reject) => {
    let pending = Buffer.alloc(0)
    let missedPongs = 0
    let closed = false
    let heartbeat: ReturnType<typeof setInterval> | null = null

    const send = (message: CastMessage) => {
      if (closed) {
        return
      }

      const body = encodeCastMessage(message)
      const header = Buffer.alloc(4)
      header.writeUInt32BE(body.length)
      socket.write(Buffer.concat([header, body]))
    }

    const close = () => {
      if (closed) {
        return
      }

      closed = true

      if (heartbeat !== null) {
        clearInterval(heartbeat)
      }

      socket.destroy()
      onClosed()
    }

    const platform = (namespace: string, data: Record<string, unknown>) =>
      send({ sourceId: 'sender-0', destinationId: 'receiver-0', namespace, data })

    const handle = (message: CastMessage) => {
      if (message.namespace === HEARTBEAT_NAMESPACE) {
        if (message.data.type === 'PING') {
          send({ sourceId: message.destinationId, destinationId: message.sourceId, namespace: HEARTBEAT_NAMESPACE, data: { type: 'PONG' } })
        } else if (message.data.type === 'PONG') {
          missedPongs = 0
        }

        return
      }

      onMessage(message)
    }

    const socket = connect({ host, port, rejectUnauthorized: false, timeout: CONNECT_TIMEOUT_MS }, () => {
      socket.setTimeout(0)
      platform(CONNECTION_NAMESPACE, { type: 'CONNECT' })
      heartbeat = setInterval(() => {
        if (++missedPongs > MISSED_PONGS_ALLOWED) {
          close()
          return
        }

        platform(HEARTBEAT_NAMESPACE, { type: 'PING' })
      }, HEARTBEAT_INTERVAL_MS)
      resolve({ send, close })
    })

    socket.on('data', (chunk: Buffer) => {
      pending = Buffer.concat([pending, chunk])

      while (pending.length >= 4) {
        const length = pending.readUInt32BE(0)

        if (pending.length < 4 + length) {
          break
        }

        const message = decodeCastMessage(pending.subarray(4, 4 + length))
        pending = pending.subarray(4 + length)

        if (message !== null) {
          handle(message)
        }
      }
    })

    socket.on('timeout', () => {
      socket.destroy(new Error(`Couldn't reach ${host}`))
    })

    socket.on('error', (error) => {
      if (heartbeat === null) {
        reject(error)
      }

      close()
    })

    socket.on('close', close)
  })
}
