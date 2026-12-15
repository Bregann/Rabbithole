import { describe, expect, it } from 'vitest'
import type { CastDevice } from '../../interfaces/cast/CastDevice'
import { castDeviceDetail, castSearchingLabel } from './castHelper'

const device = (overrides: Partial<CastDevice>): CastDevice =>
  ({ id: 'id', kind: 'chromecast', name: 'Living Room', model: null, hasScreen: false, ...overrides })

describe('castDeviceDetail', () => {
  it('names the protocol and model', () => {
    expect(castDeviceDetail(device({ model: 'Google Nest Mini' }), false)).toBe('Chromecast · Google Nest Mini')
  })

  it('names only the protocol when the model says nothing more', () => {
    expect(castDeviceDetail(device({ kind: 'sonos', model: 'Sonos' }), false)).toBe('Sonos')
    expect(castDeviceDetail(device({ kind: 'dlna', model: null }), false)).toBe('DLNA')
  })

  it('says when it is connecting', () => {
    expect(castDeviceDetail(device({ model: 'Google Nest Mini' }), true)).toBe('Connecting…')
  })
})

describe('castSearchingLabel', () => {
  it('says it is still looking once something is found', () => {
    expect(castSearchingLabel(0)).toBe('Looking for speakers and TVs on your network…')
    expect(castSearchingLabel(2)).toBe('Still looking for more on your network…')
  })
})
