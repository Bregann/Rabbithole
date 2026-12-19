import { describe, expect, it } from 'vitest'
import { decadeStationName, hasDecadeStation, isSameStation, libraryStation, stationOf, stationSource } from './stationHelper'

describe('station sources', () => {
  it('read back the station they were made from', () => {
    expect(stationOf(stationSource(libraryStation, 'Rabbithole Radio'))).toEqual(libraryStation)
    expect(stationOf(stationSource({ kind: 'Genre', id: 'Rock: Classic' }, 'Rock Radio'))).toEqual({ kind: 'Genre', id: 'Rock: Classic' })
    expect(stationOf(stationSource({ kind: 'Decade', id: '1990' }, '90s Radio'))).toEqual({ kind: 'Decade', id: '1990' })
  })

  it("aren't stations when they come from anywhere else", () => {
    expect(stationOf(null)).toBeNull()
    expect(stationOf({ kind: 'radio', id: 'song:abc', name: 'Radio' })).toBeNull()
    expect(stationOf({ kind: 'station', id: 'Nonsense:abc', name: 'Radio' })).toBeNull()
    expect(stationOf({ kind: 'station', id: 'Library', name: 'Radio' })).toBeNull()
  })
})

describe('decade station names', () => {
  it('match the server', () => {
    expect(decadeStationName(1990)).toBe('90s Radio')
    expect(decadeStationName(1900)).toBe('00s Radio')
    expect(decadeStationName(2010)).toBe('2010s Radio')
  })
})

describe('matching stations', () => {
  it('needs the same kind and id', () => {
    expect(isSameStation(libraryStation, { kind: 'Library', id: null })).toBe(true)
    expect(isSameStation({ kind: 'Genre', id: 'Rock' }, { kind: 'Genre', id: 'Pop' })).toBe(false)
    expect(isSameStation({ kind: 'Genre', id: '1990' }, { kind: 'Decade', id: '1990' })).toBe(false)
    expect(isSameStation(null, libraryStation)).toBe(false)
  })

  it('only offers the decades the server plays', () => {
    expect(hasDecadeStation(1890)).toBe(false)
    expect(hasDecadeStation(1900)).toBe(true)
    expect(hasDecadeStation(2020)).toBe(true)
  })
})
