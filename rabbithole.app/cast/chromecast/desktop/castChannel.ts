import { CastProtocolMessage, DesktopChromecast } from '@/interfaces/desktop/DesktopBridge'

const REQUEST_TIMEOUT_MS = 10000
const SENDER_ID = 'sender-0'

export const RECEIVER_NAMESPACE = 'urn:x-cast:com.google.cast.receiver'
export const CONNECTION_NAMESPACE = 'urn:x-cast:com.google.cast.tp.connection'
export const MEDIA_NAMESPACE = 'urn:x-cast:com.google.cast.media'

export type CastPayload = Record<string, unknown>

/** Reply types that mean a request failed */
const ERROR_TYPES = new Set(['LOAD_FAILED', 'LOAD_CANCELLED', 'INVALID_REQUEST', 'INVALID_PLAYER_STATE', 'LAUNCH_ERROR', 'ERROR'])

/**
 * One Cast protocol connection, through the desktop app: send to a receiver or the app on it, ask and wait for the
 * reply (matched by requestId), or listen to what it says.
 */
export function createCastChannel(chromecast: DesktopChromecast, connectionId: string) {
  let nextRequestId = 1
  const listeners = new Set<(_message: CastProtocolMessage) => void>()
  const stopMessages = chromecast.onMessage(connectionId, (message) => listeners.forEach((listener) => listener(message)))

  const send = (destinationId: string, namespace: string, data: CastPayload) =>
    chromecast.send(connectionId, { sourceId: SENDER_ID, destinationId, namespace, data })

  const onMessage = (namespace: string, listener: (_data: CastPayload, _sourceId: string) => void) => {
    const handler = (message: CastProtocolMessage) => {
      if (message.namespace === namespace) {
        listener(message.data, message.sourceId)
      }
    }

    listeners.add(handler)
    return () => {
      listeners.delete(handler)
    }
  }

  /** Waits for a message on `namespace` that `matches`, for up to `timeoutMs` */
  const waitFor = (namespace: string, matches: (_data: CastPayload) => boolean, timeoutMs = REQUEST_TIMEOUT_MS) =>
    new Promise<CastPayload>((resolve, reject) => {
      const timer = setTimeout(() => {
        stop()
        reject(new Error('The speaker didn\'t answer'))
      }, timeoutMs)

      const stop = onMessage(namespace, (data) => {
        if (matches(data)) {
          clearTimeout(timer)
          stop()
          resolve(data)
        }
      })
    })

  const request = async (destinationId: string, namespace: string, data: CastPayload): Promise<CastPayload> => {
    const requestId = nextRequestId++
    const reply = waitFor(namespace, (message) => message.requestId === requestId)
    await send(destinationId, namespace, { ...data, requestId })
    const answer = await reply

    if (ERROR_TYPES.has(String(answer.type))) {
      throw new Error(`The speaker refused ${String(data.type)} (${String(answer.reason ?? answer.type)})`)
    }

    return answer
  }

  return {
    send,
    request,
    onMessage,
    waitFor,
    onClosed: (listener: () => void) => chromecast.onClosed(connectionId, listener),
    close: () => {
      stopMessages()
      listeners.clear()
      return chromecast.close(connectionId)
    },
  }
}

export type CastChannel = ReturnType<typeof createCastChannel>
