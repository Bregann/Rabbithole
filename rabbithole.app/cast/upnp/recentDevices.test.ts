import { describe, expect, it } from 'vitest'
import type { CastDevice } from '../../interfaces/cast/CastDevice'
import { createRecentDevices, FORGET_AFTER_MS } from './recentDevices'

const found = (id: string, name = id) => ({ device: { id, kind: 'dlna', name, model: null, hasScreen: false } as CastDevice })
const names = (list: { device: CastDevice }[]) => list.map((each) => each.device.name)

describe('recent devices', () => {
  it('keeps a device that missed a search', () => {
    let time = 0
    const recent = createRecentDevices(() => time)
    recent.update([found('kitchen'), found('provisioning')])

    time = 10500
    expect(names(recent.update([found('kitchen')]))).toEqual(['kitchen', 'provisioning'])
  })

  it('keeps every device when a search finds nothing', () => {
    let time = 0
    const recent = createRecentDevices(() => time)
    recent.update([found('kitchen')])

    time = 10500
    expect(names(recent.update([]))).toEqual(['kitchen'])
  })

  it('forgets a device once it has missed searches for longer than the window', () => {
    let time = 0
    const recent = createRecentDevices(() => time)
    recent.update([found('kitchen'), found('office')])

    time = FORGET_AFTER_MS + 1
    expect(names(recent.update([found('kitchen')]))).toEqual(['kitchen'])
  })

  it('updates a device found again in place', () => {
    let time = 0
    const recent = createRecentDevices(() => time)
    recent.update([found('sonos:office', 'Office Left'), found('sonos:kitchen', 'Kitchen')])

    time = 10500
    expect(names(recent.update([found('sonos:office', 'Office Left + 1')]))).toEqual(['Office Left + 1', 'Kitchen'])
  })
})
