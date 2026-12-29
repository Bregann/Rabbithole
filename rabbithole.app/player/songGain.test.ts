import { describe, expect, it } from 'vitest'
import { gainFactor, songGainDb } from '@/player/songGain'

describe('songGainDb', () => {
  it('brings loud and quiet songs to the same loudness', () => {
    const loud = -7
    const quiet = -20

    expect(loud + songGainDb(loud, 'Normal')).toBe(quiet + songGainDb(quiet, 'Normal'))
    expect(songGainDb(loud, 'Normal')).toBe(-7)
    expect(songGainDb(quiet, 'Normal')).toBe(6)
  })

  it('turns quiet songs up more in Loud, and less in Quiet', () => {
    expect(songGainDb(-20, 'Quiet')).toBe(1)
    expect(songGainDb(-20, 'Loud')).toBe(9)
  })

  it('stops short of turning a very quiet song all the way up', () => {
    expect(songGainDb(-40, 'Loud')).toBe(12)
  })

  it('leaves a song alone when levelling is off or its loudness is not known', () => {
    expect(songGainDb(-7, 'Off')).toBe(0)
    expect(songGainDb(undefined, 'Normal')).toBe(0)
    expect(songGainDb(null, 'Normal')).toBe(0)
  })
})

describe('gainFactor', () => {
  it('halves the audio for about -6 dB and doubles it for 6', () => {
    expect(gainFactor(0)).toBe(1)
    expect(gainFactor(-6)).toBeCloseTo(0.5, 2)
    expect(gainFactor(6)).toBeCloseTo(2, 2)
  })
})
