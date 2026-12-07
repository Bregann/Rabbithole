import { randomUUID } from 'crypto'
import { createConnection, Socket } from 'net'
import { decodeDiscordFrames, DiscordFrame, DiscordOpcodes, encodeDiscordFrame } from './discordFrames'
import { discordPipePaths } from './discordPipes'
import { DiscordActivity } from './discordActivity'

const CONNECT_TIMEOUT_MS = 5000

export interface DiscordConnection {
  clientId: string
  /** Null clears what's shown */
  setActivity: (_activity: DiscordActivity | null) => void
  close: () => void
}

const openSocket = (path: string) => new Promise<Socket>((resolve, reject) => {
  const socket = createConnection(path)
  socket.once('connect', () => {
    socket.removeAllListeners('error')
    resolve(socket)
  })
  socket.once('error', (error) => {
    socket.destroy()
    reject(error)
  })
})

/** The first pipe a running Discord answers on; rejects when Discord isn't running */
const openDiscordSocket = async (): Promise<Socket> => {
  for (const path of discordPipePaths()) {
    try {
      return await openSocket(path)
    } catch {
      // Not this one
    }
  }

  throw new Error('Discord isn\'t running')
}

/**
 * Connects to the Discord app on this computer as the given Discord application and waits for it to be ready.
 * `onClosed` runs once, when Discord goes away or the connection is closed.
 */
export async function connectToDiscord(clientId: string, onClosed: () => void): Promise<DiscordConnection> {
  const socket = await openDiscordSocket()
  let received: Buffer = Buffer.alloc(0)
  let closed = false

  const close = () => {
    if (!closed) {
      closed = true
      socket.destroy()
      onClosed()
    }
  }

  const send = (op: number, data: unknown) => {
    if (!closed) {
      socket.write(encodeDiscordFrame(op, data))
    }
  }

  return new Promise<DiscordConnection>((resolve, reject) => {
    let ready = false
    const timeout = setTimeout(() => fail(new Error('Discord didn\'t answer')), CONNECT_TIMEOUT_MS)

    const fail = (error: Error) => {
      clearTimeout(timeout)
      close()
      reject(error)
    }

    const handle = (frame: DiscordFrame) => {
      switch (frame.op) {
        case DiscordOpcodes.Ping:
          send(DiscordOpcodes.Pong, frame.data)
          break
        case DiscordOpcodes.Close:
          // e.g. an unknown application id
          console.warn(`[Discord] Closed by Discord: ${String(frame.data.message ?? frame.data.code)}`)
          close()
          break
        case DiscordOpcodes.Frame:
          if (!ready && frame.data.evt === 'READY') {
            ready = true
            clearTimeout(timeout)
            resolve({
              clientId,
              setActivity: (activity) => send(DiscordOpcodes.Frame, {
                cmd: 'SET_ACTIVITY',
                // Leaving the activity out clears it
                args: activity === null ? { pid: process.pid } : { pid: process.pid, activity },
                nonce: randomUUID(),
              }),
              close,
            })
          } else if (frame.data.evt === 'ERROR') {
            const error = frame.data.data as { message?: string } | undefined
            console.warn(`[Discord] ${String(frame.data.cmd)} failed: ${error?.message ?? 'unknown error'}`)
          }
          break
      }
    }

    socket.on('data', (chunk: Buffer) => {
      try {
        const { frames, rest } = decodeDiscordFrames(Buffer.concat([received, chunk]))
        received = rest
        frames.forEach(handle)
      } catch {
        // Not something Discord would send
        close()
      }
    })

    socket.on('error', () => close())
    socket.on('close', () => {
      close()

      if (!ready) {
        fail(new Error('Discord closed the connection'))
      }
    })

    send(DiscordOpcodes.Handshake, { v: 1, client_id: clientId })
  })
}
