import { CastMessage } from '../../shared/bridgeTypes'

/**
 * The Cast protocol's CastMessage protobuf, written by hand: it's six fields, only text payloads are used, and it
 * saves a protobuf dependency.
 *   1 protocol_version (varint, 0)   2 source_id   3 destination_id   4 namespace
 *   5 payload_type (varint, 0 = string)   6 payload_utf8
 */

const varint = (value: number): number[] => {
  const bytes: number[] = []
  let rest = value

  while (rest > 0x7f) {
    bytes.push((rest & 0x7f) | 0x80)
    rest >>>= 7
  }

  bytes.push(rest)
  return bytes
}

const stringField = (field: number, value: string): Buffer => {
  const text = Buffer.from(value, 'utf8')
  return Buffer.concat([Buffer.from([(field << 3) | 2, ...varint(text.length)]), text])
}

const varintField = (field: number, value: number) => Buffer.from([field << 3, ...varint(value)])

export function encodeCastMessage(message: CastMessage): Buffer {
  return Buffer.concat([
    varintField(1, 0),
    stringField(2, message.sourceId),
    stringField(3, message.destinationId),
    stringField(4, message.namespace),
    varintField(5, 0),
    stringField(6, JSON.stringify(message.data)),
  ])
}

/** Null for a message that isn't a JSON text message (binary payloads are only used for device auth) */
export function decodeCastMessage(buffer: Buffer): CastMessage | null {
  const fields: Record<number, string> = {}
  let offset = 0

  const readVarint = () => {
    let value = 0
    let shift = 0
    let byte: number

    do {
      byte = buffer[offset++]
      value += (byte & 0x7f) * 2 ** shift
      shift += 7
    } while (byte & 0x80 && offset < buffer.length)

    return value
  }

  while (offset < buffer.length) {
    const tag = readVarint()
    const field = tag >>> 3
    const wireType = tag & 7

    if (wireType === 0) {
      readVarint()
    } else if (wireType === 2) {
      const length = readVarint()
      fields[field] = buffer.toString('utf8', offset, offset + length)
      offset += length
    } else {
      return null
    }
  }

  if (fields[6] === undefined) {
    return null
  }

  try {
    return { sourceId: fields[2] ?? '', destinationId: fields[3] ?? '', namespace: fields[4] ?? '', data: JSON.parse(fields[6]) }
  } catch {
    return null
  }
}
