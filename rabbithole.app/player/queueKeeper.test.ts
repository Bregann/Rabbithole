import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { SavePlayQueueRequest } from '@/interfaces/api/player/SavePlayQueueRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { QueueSnapshot } from '@/interfaces/player/SavedQueue'
import { queueKeeper } from '@/player/queueKeeper'

const files = vi.hoisted(() => new Map<string, string>())
const post = vi.hoisted(() => vi.fn<(_url: string, _body: SavePlayQueueRequest) => Promise<unknown>>())

vi.mock('@/helpers/api/apiClient', () => ({ authApiClient: { post } }))
vi.mock('@/helpers/queue', () => ({
  queueStorage: {
    read: async (name: string) => files.get(name) ?? null,
    write: async (name: string, json: string) => {
      files.set(name, json)
    },
    remove: async (name: string) => {
      files.delete(name)
    },
  },
}))

const song = (id: string) => ({ id, title: id, kind: 'Song' }) as SongItem
const oneSong: QueueSnapshot = { songs: [song('old')], index: 0, positionSeconds: 0, source: null }
const playlist: QueueSnapshot = {
  songs: [song('a'), song('b'), song('c')], index: 0, positionSeconds: 0, source: { kind: 'playlist', id: 'p-1', name: 'Mix' },
}

const sentCurrentSongs = () => post.mock.calls.map(([, body]) => body.currentSongId)
const settle = () => vi.advanceTimersByTimeAsync(0)

/** The app is in the background: the clock moves on, but no timer runs */
const passFrozen = (ms: number) => vi.setSystemTime(Date.now() + ms)

beforeEach(async () => {
  vi.useFakeTimers()
  await queueKeeper.clear()
  post.mockReset().mockResolvedValue({ status: 200 })
})

afterEach(() => {
  vi.useRealTimers()
})

describe('queueKeeper', () => {
  it('saves once after skipping through songs', async () => {
    queueKeeper.changed('ben', playlist, false)
    queueKeeper.changed('ben', { ...playlist, index: 1 }, false)
    queueKeeper.changed('ben', { ...playlist, index: 2 }, false)
    await vi.advanceTimersByTimeAsync(2_000)

    expect(sentCurrentSongs()).toEqual(['c'])
  })

  it('saves from the progress updates when the screen goes off before the timer comes', async () => {
    queueKeeper.changed('ben', playlist, false)
    passFrozen(2_500)
    queueKeeper.progressed(2.5)
    await settle()

    expect(post).toHaveBeenCalledWith('/api/Player/SavePlayQueue', { songIds: ['a', 'b', 'c'], currentSongId: 'a', positionMs: 2500 })
  })

  it('keeps the place on the device while it plays, so closing the app loses seconds, not the song', async () => {
    queueKeeper.changed('ben', oneSong, true)
    queueKeeper.changed('ben', playlist, true)
    await settle()

    for (let second = 1; second <= 40; second += 1) {
      passFrozen(1_000)
      queueKeeper.progressed(second)
    }

    const kept = await queueKeeper.load('ben')
    expect(kept?.songs.map((x) => x.id)).toEqual(['a', 'b', 'c'])
    expect(kept?.source).toEqual(playlist.source)
    expect(kept?.positionSeconds).toBeGreaterThanOrEqual(25)
  })

  it('never lets a slow save land after a newer one', async () => {
    let finishFirst = () => {}
    post.mockImplementationOnce(() => new Promise((resolve) => {
      finishFirst = () => resolve({ status: 200 })
    }))

    queueKeeper.changed('ben', oneSong, true)
    queueKeeper.changed('ben', playlist, true)
    await settle()
    expect(sentCurrentSongs()).toEqual(['old'])

    finishFirst()
    await settle()
    expect(sentCurrentSongs()).toEqual(['old', 'a'])
    expect((await queueKeeper.load('ben'))?.isOnServer).toBe(true)
  })

  it('keeps a queue that never reached the server, and says so', async () => {
    post.mockRejectedValue(new Error('No connection'))
    queueKeeper.changed('ben', playlist, true)
    await settle()

    expect(await queueKeeper.load('ben')).toMatchObject({ index: 0, isOnServer: false })
  })

  it('tries again while it plays after a save fails', async () => {
    post.mockRejectedValueOnce(new Error('No connection'))
    queueKeeper.changed('ben', playlist, true)
    await settle()
    passFrozen(61_000)
    queueKeeper.progressed(61)
    await settle()

    expect(post).toHaveBeenCalledTimes(2)
  })

  it('sends nothing of the old queue once the car or another device has taken over', async () => {
    queueKeeper.changed('ben', oneSong, false)
    queueKeeper.forget()
    await vi.advanceTimersByTimeAsync(5_000)
    queueKeeper.progressed(10)
    queueKeeper.flush()
    await settle()

    expect(post).not.toHaveBeenCalled()
  })

  it('starts at the chosen song when the app was closed before the place was written', async () => {
    queueKeeper.changed('ben', oneSong, true)
    await settle()
    const oldPlace = files.get('place')!
    queueKeeper.changed('ben', { ...playlist, index: 2 }, true)
    await settle()
    files.set('place', oldPlace)

    expect(await queueKeeper.load('ben')).toMatchObject({ index: 2, positionSeconds: 0, isOnServer: false })
  })

  it('remembers that the queue was emptied, here and on the server', async () => {
    queueKeeper.changed('ben', { songs: [], index: -1, positionSeconds: 0, source: null }, true)
    await settle()

    expect((await queueKeeper.load('ben'))?.songs).toEqual([])
    expect(post).toHaveBeenCalledWith('/api/Player/SavePlayQueue', { songIds: [], currentSongId: null, positionMs: 0 })
  })

  it("doesn't give one user's queue to another", async () => {
    queueKeeper.changed('ben', playlist, true)
    await settle()

    expect(await queueKeeper.load('sam')).toBeNull()
  })

  it('fails when another device is waiting for the queue and it cannot be saved', async () => {
    post.mockRejectedValue(new Error('No connection'))

    await expect(queueKeeper.saveNow('ben', playlist)).rejects.toThrow('No connection')
  })
})
