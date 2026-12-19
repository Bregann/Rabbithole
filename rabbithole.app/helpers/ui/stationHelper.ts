import { StationKind } from '@/interfaces/api/enums/StationKind'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { StationRef } from '@/interfaces/stations/StationRef'

const stationKinds: StationKind[] = ['Library', 'Playlist', 'Genre', 'Decade']

/** Rabbithole Radio: the whole library */
export const libraryStation: StationRef = { kind: 'Library', id: null }

/** The station a queue plays, kept in its source as "Kind:id" so more songs can be fetched for it as it runs low */
export const stationSource = (station: StationRef, name: string): PlaySource =>
  ({ kind: 'station', id: `${station.kind}:${station.id ?? ''}`, name })

/** The station a source plays, or null when it isn't a station */
export const stationOf = (source: PlaySource | null): StationRef | null => {
  if (source === null || source.kind !== 'station' || source.id === null) {
    return null
  }

  const split = source.id.indexOf(':')
  if (split < 0) {
    return null
  }

  const kind = source.id.slice(0, split) as StationKind
  if (!stationKinds.includes(kind)) {
    return null
  }

  const id = source.id.slice(split + 1)
  return { kind, id: id === '' ? null : id }
}

/** A decade station's name before it's tuned in to, as the server names it: the 90s, the 2000s */
export const decadeStationName = (decade: number): string =>
  decade >= 1900 && decade < 2000 ? `${String(decade % 100).padStart(2, '0')}s Radio` : `${decade}s Radio`

/** Whether two stations are the same one, e.g. the one a tile tunes in to and the one playing */
export const isSameStation = (a: StationRef | null, b: StationRef | null): boolean =>
  a !== null && b !== null && a.kind === b.kind && a.id === b.id

/** The server's decade stations start at 1900 */
export const hasDecadeStation = (decade: number): boolean => decade >= 1900 && decade <= 2100
