import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { SongLevelItem } from '@/interfaces/api/player/GetSongLevelsDto'

const fake = vi.hoisted(() => ({ stored: new Map<string, string>(), post: vi.fn() }))

vi.mock('@/helpers/api/apiClient', () => ({ authApiClient: { post: fake.post } }))
vi.mock('@/helpers/queue', () => ({
  queueStorage: {
    read: async (name: string) => fake.stored.get(name) ?? null,
    write: async (name: string, json: string) => void fake.stored.set(name, json),
    remove: async (name: string) => void fake.stored.delete(name),
  },
}))

const answer = (...levels: SongLevelItem[]) => ({ status: 200, data: { levels } })

/** A fresh copy of the module, as after the app starts */
const start = async () => {
  vi.resetModules()
  return (await import('@/player/songLevels')).songLevels
}

describe('songLevels', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    fake.stored.clear()
    fake.post.mockReset().mockResolvedValue(answer())
  })

  afterEach(() => {
    vi.useRealTimers()
  })

  it('asks for the songs coming up and says when they are known', async () => {
    const songLevels = await start()
    const listener = vi.fn()
    songLevels.subscribe(listener)
    fake.post.mockResolvedValue(answer({ songId: 'a', loudnessLufs: -8 }, { songId: 'b', loudnessLufs: null }))

    await songLevels.want(['a', 'b'])

    expect(fake.post).toHaveBeenCalledWith('/api/Player/GetSongLevels', { songIds: ['a', 'b'], measureMissing: true })
    expect(songLevels.get('a')).toBe(-8)
    expect(songLevels.get('b')).toBeNull()
    expect(songLevels.get('c')).toBeUndefined()
    expect(listener).toHaveBeenCalled()
  })

  it('asks again, less and less often, for a song still being measured, then stops', async () => {
    const songLevels = await start()
    await songLevels.want(['a'])

    songLevels.progressed()
    expect(fake.post).toHaveBeenCalledTimes(1)

    await vi.advanceTimersByTimeAsync(5_000)
    songLevels.progressed()
    await vi.advanceTimersByTimeAsync(5_000)
    songLevels.progressed()
    expect(fake.post).toHaveBeenCalledTimes(2)

    fake.post.mockResolvedValue(answer({ songId: 'a', loudnessLufs: -12 }))
    await vi.advanceTimersByTimeAsync(5_000)
    songLevels.progressed()
    await vi.advanceTimersByTimeAsync(120_000)
    songLevels.progressed()

    expect(fake.post).toHaveBeenCalledTimes(3)
    expect(songLevels.get('a')).toBe(-12)
  })

  it('does not ask again for songs it has just been told about', async () => {
    const songLevels = await start()
    fake.post.mockResolvedValue(answer({ songId: 'a', loudnessLufs: -8 }, { songId: 'b', loudnessLufs: -9 }))
    await songLevels.want(['a', 'b'])
    await songLevels.want(['b', 'c'])

    expect(fake.post).toHaveBeenLastCalledWith('/api/Player/GetSongLevels', { songIds: ['c'], measureMissing: true })
  })

  it('remembers them for the next start, with no connection', async () => {
    fake.post.mockResolvedValue(answer({ songId: 'a', loudnessLufs: -8 }))
    await (await start()).fetchKnown(['a'])

    const songLevels = await start()
    fake.post.mockRejectedValue(new Error('offline'))
    await songLevels.want(['a'])

    expect(songLevels.get('a')).toBe(-8)
  })

  it('fetches downloads in batches, without having them measured', async () => {
    const songLevels = await start()
    await songLevels.fetchKnown(Array.from({ length: 150 }, (_, i) => `s-${i}`))

    expect(fake.post.mock.calls.map(([, request]) => [request.songIds.length, request.measureMissing])).toEqual([[100, false], [50, false]])
  })
})
