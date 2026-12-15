import type { CastDevice } from '@/interfaces/cast/CastDevice'

/**
 * Every protocol's devices in one list, by name, so a row stays where it is as searches come back in a different
 * order. The same name twice (a TV found over Chromecast and DLNA) is ordered by protocol
 */
export const sortCastDevices = (devices: CastDevice[]): CastDevice[] =>
  [...devices].sort((a, b) =>
    a.name.localeCompare(b.name, undefined, { sensitivity: 'base', numeric: true })
    || a.kind.localeCompare(b.kind)
    || a.id.localeCompare(b.id))
