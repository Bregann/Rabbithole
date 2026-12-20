import { describe, expect, it } from 'vitest'
import { buildPlaylistWindow, WINDOW_AHEAD } from '@/player/playlistWindow'
import { SongItem } from '@/interfaces/api/shared/SongItem'

const queue = Array.from({ length: 40 }, (_, i) => ({ id: `song-${i}` }) as SongItem)
const ids = (index: number, ahead?: number) => buildPlaylistWindow(queue, index, 'off', ahead).entries.map((entry) => entry.queueIndex)

describe('buildPlaylistWindow', () => {
  it('holds one song before the current one and WINDOW_AHEAD after it', () => {
    expect(ids(10)).toHaveLength(WINDOW_AHEAD + 2)
    expect(ids(10)[0]).toBe(9)
  })

  it('holds as many songs ahead as the engine asks for', () => {
    expect(ids(10, 20)).toEqual(Array.from({ length: 22 }, (_, i) => 9 + i))
  })

  it('stops at the end of the queue', () => {
    expect(ids(35, 20)).toEqual([34, 35, 36, 37, 38, 39])
  })

  it('covers a short queue whole, so repeat all loops on the engine', () => {
    const short = queue.slice(0, 8)
    const window = buildPlaylistWindow(short, 3, 'all', 20)

    expect(window.entries).toHaveLength(8)
    expect(window.coversQueue).toBe(true)
  })
})
