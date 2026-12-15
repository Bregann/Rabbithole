import { describe, expect, it } from 'vitest'
import type { CastDevice, CastDeviceKind } from '../interfaces/cast/CastDevice'
import { sortCastDevices } from './sortCastDevices'

const device = (kind: CastDeviceKind, name: string): CastDevice => ({ id: `${kind}:${name}`, kind, name, model: null, hasScreen: false })

describe('sortCastDevices', () => {
  it('lists every protocol\'s devices by name', () => {
    const sorted = sortCastDevices([device('chromecast', 'Office'), device('sonos', 'kitchen'), device('dlna', 'Bedroom')])
    expect(sorted.map((each) => each.name)).toEqual(['Bedroom', 'kitchen', 'Office'])
  })

  it('keeps the same order whichever order searches answer in', () => {
    const devices = [device('sonos', 'Speaker 10'), device('dlna', 'Speaker 2'), device('dlna', 'Lounge'), device('chromecast', 'Lounge')]
    const ids = (list: CastDevice[]) => list.map((each) => each.id)

    expect(ids(sortCastDevices(devices))).toEqual(['chromecast:Lounge', 'dlna:Lounge', 'dlna:Speaker 2', 'sonos:Speaker 10'])
    expect(ids(sortCastDevices([...devices].reverse()))).toEqual(ids(sortCastDevices(devices)))
  })
})
