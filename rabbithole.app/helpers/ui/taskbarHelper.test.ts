import { describe, expect, it } from 'vitest'
import { toTaskbarPlayback } from './taskbarHelper'

describe('toTaskbarPlayback', () => {
  it('hides the buttons with nothing to play', () => {
    expect(toTaskbarPlayback({ hasSong: false, isPlaying: false, index: -1, queueLength: 0, repeat: 'off' }))
      .toEqual({ hasSong: false, isPlaying: false, canGoPrevious: false, canGoNext: false })
  })

  it('offers next while there\'s a song after this one', () => {
    expect(toTaskbarPlayback({ hasSong: true, isPlaying: true, index: 0, queueLength: 3, repeat: 'off' }).canGoNext).toBe(true)
    expect(toTaskbarPlayback({ hasSong: true, isPlaying: true, index: 2, queueLength: 3, repeat: 'off' }).canGoNext).toBe(false)
  })

  it('offers next at the end when the queue repeats', () => {
    expect(toTaskbarPlayback({ hasSong: true, isPlaying: false, index: 2, queueLength: 3, repeat: 'all' }).canGoNext).toBe(true)
  })

  it('always offers previous, which starts the song again', () => {
    expect(toTaskbarPlayback({ hasSong: true, isPlaying: false, index: 0, queueLength: 1, repeat: 'off' }).canGoPrevious).toBe(true)
  })
})
