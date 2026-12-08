/**
 * Discord's local RPC framing: each message is an opcode and a length (both 32-bit little-endian) then that many bytes
 * of JSON.
 */

export const DiscordOpcodes = {
  Handshake: 0,
  Frame: 1,
  Close: 2,
  Ping: 3,
  Pong: 4,
} as const

export interface DiscordFrame {
  op: number
  data: Record<string, unknown>
}

const HEADER_BYTES = 8

export function encodeDiscordFrame(op: number, data: unknown): Buffer {
  const json = Buffer.from(JSON.stringify(data), 'utf8')
  const header = Buffer.alloc(HEADER_BYTES)
  header.writeInt32LE(op, 0)
  header.writeInt32LE(json.length, 4)
  return Buffer.concat([header, json])
}

/** Splits what's arrived into whole frames; `rest` is the start of the next one, kept for when the rest of it arrives */
export function decodeDiscordFrames(received: Buffer): { frames: DiscordFrame[], rest: Buffer } {
  const frames: DiscordFrame[] = []
  let offset = 0

  while (received.length - offset >= HEADER_BYTES) {
    const op = received.readInt32LE(offset)
    const length = received.readInt32LE(offset + 4)

    if (received.length - offset - HEADER_BYTES < length) {
      break
    }

    const json = received.subarray(offset + HEADER_BYTES, offset + HEADER_BYTES + length).toString('utf8')
    frames.push({ op, data: JSON.parse(json) as Record<string, unknown> })
    offset += HEADER_BYTES + length
  }

  return { frames, rest: received.subarray(offset) }
}
