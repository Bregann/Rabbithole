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

  it("hold the user's shuffle and give it back when something else plays", () => {
    const shuffled = { ...initialPlayerState, shuffle: true }
    const album: PlaySource = { kind: 'album', id: 'al-1', name: 'Album' }
    const songs = [song('a-1'), song('a-2'), song('a-3')]

    const onStation = playerReducer(shuffled, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: false, seed: 1, startSeconds: 0 })
    const again = playerReducer(onStation, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: false, seed: 1, startSeconds: 0 })
    const after = playerReducer(again, { type: 'play', songs, startIndex: 0, source: album, shuffle: false, seed: 5, startSeconds: 0 })

    expect(onStation.shuffle).toBe(false)
    expect(again.shuffleHeld).toBe(true)
    expect(after.shuffle).toBe(true)
    expect(after.shuffleHeld).toBe(false)
  })

  it('start a new queue every time one is tuned in, even the same station', () => {
    const first = playerReducer(initialPlayerState, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: false, seed: 1, startSeconds: 0 })
    const refilled = playerReducer(first, { type: 'addToEnd', songs: [song('s-4')] })
    const retuned = playerReducer(refilled, { type: 'play', songs: batch, startIndex: 0, source: station, shuffle: false, seed: 1, startSeconds: 0 })

    expect(refilled.queueId).toBe(first.queueId)
    expect(retuned.queueId).not.toBe(first.queueId)
  })

  it('still shuffles anything else', () => {
    const state = playerReducer(initialPlayerState, {
      type: 'play', songs: batch, startIndex: 0, source: { kind: 'album', id: 'al-1', name: 'Album' }, shuffle: true, seed: 42, startSeconds: 0,
    })

    expect(state.shuffle).toBe(true)
  })
})

describe('bringing the queue back', () => {
  const songs = [song('s-1'), song('s-2'), song('s-1'), song('s-3')]
  const playlist: PlaySource = { kind: 'playlist', id: 'p-1', name: 'Mix' }

  it("carries on from this device's place, even at a song that's in the queue twice", () => {
    const state = playerReducer(initialPlayerState, { type: 'restore', songs, currentSongId: null, positionSeconds: 42, index: 2, source: playlist })

    expect(state.index).toBe(2)
    expect(state.source).toEqual(playlist)
    expect(state.loadRequest).toMatchObject({ startSeconds: 42, autoplay: false })
  })

  it("finds the current song in the server's queue", () => {
    const state = playerReducer(initialPlayerState, { type: 'restore', songs, currentSongId: 's-3', positionSeconds: 0 })

    expect(state.index).toBe(3)
    expect(state.source?.kind).toBe('queue')
  })
})
