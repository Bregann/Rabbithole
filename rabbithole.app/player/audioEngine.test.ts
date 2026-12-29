import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AudioEngineEvents, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { audioEngine } from '@/player/audioEngine'

/**
 * Stands in for Android's playlist: it reads its status when something happens but delivers it later, and like
 * ExoPlayer it counts being emptied while something is loaded as having ended.
 */
const android = vi.hoisted(() => {
  const listeners = new Map<string, (_event: unknown) => void>()
  let sources: unknown[] = []
  let ended = true
  let playing = false

  const send = (extra: object = {}) => {
    const status = {
      currentIndex: player.currentIndex, trackCount: sources.length, currentTime: 0, duration: 0, playing, isBuffering: false, didJustFinish: false, ...extra,
    }
    queueMicrotask(() => listeners.get('playlistStatusUpdate')?.(status))
  }

  const end = () => {
    if (!ended) {
      ended = true
      playing = false
      send({ didJustFinish: true })
    }
  }

  const player = {
    currentIndex: 0,
    addListener: (name: string, listener: (_event: unknown) => void) => listeners.set(name, listener),
    add: (source: unknown) => {
      sources.push(source)
      ended = false
      send()
    },
    insert: (source: unknown, index: number) => {
      sources.splice(index, 0, source)
      send()
    },
    remove: (index: number) => {
      sources.splice(index, 1)
      send()
    },
    clear: () => {
      playing = false
      sources = []
      player.currentIndex = 0
      end()
      send()
    },
    skipTo: (index: number) => {
      player.currentIndex = index
      send()
    },
    play: () => {
      playing = true
      send()
    },
    pause: () => {
      playing = false
      send()
    },
    seekTo: async () => {},
    setActiveForLockScreen: () => {},
    updateLockScreenMetadata: () => {},
    clearLockScreenControls: () => {},
  }

  return { player, end }
})

const leveller = vi.hoisted(() => ({ apply: vi.fn() }))

vi.mock('@/helpers/volume', () => ({ volumeLeveller: leveller }))
vi.mock('expo-audio', () => ({ createAudioPlaylist: () => android.player, setAudioModeAsync: async () => {} }))

const track = (id: string): AudioEngineTrack => ({
  key: `${id}#0`,
  songId: id,
  coverArtId: null,
  contentType: null,
  quality: 'High',
  url: `https://example.com/${id}`,
  title: id,
  artist: 'Artist',
  album: 'Album',
  artworkUrl: null,
  durationSeconds: 200,
  gainDb: 0,
})

const flush = () => new Promise((resolve) => setTimeout(resolve, 0))

const start = async (...ids: string[]) => {
  audioEngine.setTracks(ids.map(track), 0)
  audioEngine.play()
  await flush()
}

describe('audioEngine on Android', () => {
  const events = {
    onProgress: vi.fn(),
    onStateChange: vi.fn(),
    onTrackChange: vi.fn(),
    onEnded: vi.fn(),
    onError: vi.fn(),
  }

  beforeEach(async () => {
    audioEngine.setEvents(events as Partial<AudioEngineEvents> as AudioEngineEvents)
    audioEngine.stop()
    await flush()
    vi.clearAllMocks()
  })

  it('stays on the first song when something else is played over what was loaded', async () => {
    await start('old-1', 'old-2')
    await start('new-1', 'new-2')

    // onEnded would send the player on to new-2
    expect(events.onEnded).not.toHaveBeenCalled()
    expect(events.onTrackChange).not.toHaveBeenCalled()
    expect(events.onStateChange).toHaveBeenLastCalledWith(true, false)
  })

  it('still reports the last song finishing', async () => {
    await start('only')
    android.end()
    await flush()

    expect(events.onEnded).toHaveBeenCalledOnce()
  })

  it('still reports that it stopped', async () => {
    await start('song')
    audioEngine.stop()
    await flush()

    expect(events.onStateChange).toHaveBeenLastCalledWith(false, false)
  })

  it('plays each song with its own gain, at the volume that was set', async () => {
    audioEngine.setVolume(0.5)
    audioEngine.setTracks([{ ...track('loud'), gainDb: -7 }, { ...track('quiet'), gainDb: 6 }], 0)

    expect(leveller.apply).toHaveBeenLastCalledWith(android.player, { 'https://example.com/loud': -7, 'https://example.com/quiet': 6 }, 0.5)
    audioEngine.setVolume(1)
    expect(leveller.apply).toHaveBeenLastCalledWith(android.player, expect.anything(), 1)
  })

  it('keeps the gain of the song playing when its address changes (a new access token)', async () => {
    audioEngine.setTracks([{ ...track('song'), gainDb: -7 }], 0)
    // The song playing isn't replaced, so the player still has it at the old address
    audioEngine.setTracks([{ ...track('song'), url: 'https://example.com/song?new', gainDb: -7 }], 0)

    expect(leveller.apply.mock.lastCall?.[1]).toEqual({ 'https://example.com/song': -7, 'https://example.com/song?new': -7 })
  })

  it('forgets songs that have left the playlist', async () => {
    audioEngine.setTracks([{ ...track('old'), gainDb: -7 }], 0)
    audioEngine.setTracks([{ ...track('new'), gainDb: 2 }], 0)

    expect(leveller.apply.mock.lastCall?.[1]).toEqual({ 'https://example.com/new': 2 })
  })
})
