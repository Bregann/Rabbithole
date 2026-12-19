import { describe, expect, it } from 'vitest'
import type { SongItem } from '../interfaces/api/shared/SongItem'
import type { PlaySource } from '../interfaces/player/PlaySource'
import { playerReducer } from './playerReducer'
import { initialPlayerState } from './playerState'

const song = (id: string, kind: SongItem['kind'] = 'Song'): SongItem => ({
  id, title: id, artistName: 'Artist', artistId: null, albumName: 'Album', albumId: null, podcastId: null, audiobookId: null,
  coverArtId: null, contentType: null, durationSeconds: 200, trackNumber: null, isFavourite: false, playCount: 0, kind,
})
const station: PlaySource = { kind: 'station', id: 'Library:', name: 'Rabbithole Radio' }
const batch = [song('hostclip-1', 'HostClip'), song('s-1'), song('s-2'), song('hostclip-2', 'HostClip'), song('s-3')]

describe('stations in the player', () => {
  it('keep their order even with shuffle on, so the host speaks between the right songs', () => {
    const shuffled = { ...initialPlayerState, shuffle: true }

    const state = playerReducer(shuffled, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: true, seed: 42, startSeconds: 0 })

    expect(state.queue.map((item) => item.id)).toEqual(batch.map((item) => item.id))
    expect(state.shuffle).toBe(false)
  })

  it("can't be shuffled once playing", () => {
    const playing = playerReducer(initialPlayerState, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: false, seed: 1, startSeconds: 0 })

    expect(playerReducer(playing, { type: 'toggleShuffle', seed: 7 })).toBe(playing)
  })

  it('still shuffles anything else', () => {
    const state = playerReducer(initialPlayerState, {
      type: 'play', songs: batch, startIndex: 0, source: { kind: 'album', id: 'al-1', name: 'Album' }, shuffle: true, seed: 42, startSeconds: 0,
    })

    expect(state.shuffle).toBe(true)
  })
})
