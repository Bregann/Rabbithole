import { describe, expect, it } from 'vitest'
import { radioSeedOf, recentlyPlayedBadge, recentlyPlayedIcon } from './homeHelper'

describe('recently played tiles', () => {
  it('label everything but albums', () => {
    expect(recentlyPlayedBadge('Album')).toBeUndefined()
    expect(recentlyPlayedBadge('Song')).toBe('SONG')
    expect(recentlyPlayedBadge('Radio')).toBe('RADIO')
    expect(recentlyPlayedIcon('Radio')).toBe('radio')
  })

  it('split a radio seed into its kind and id', () => {
    expect(radioSeedOf('song:abc')).toEqual({ kind: 'song', id: 'abc' })
    expect(radioSeedOf('album:a:b')).toEqual({ kind: 'album', id: 'a:b' })
    expect(radioSeedOf('abc')).toBeNull()
    expect(radioSeedOf('song:')).toBeNull()
  })
})
