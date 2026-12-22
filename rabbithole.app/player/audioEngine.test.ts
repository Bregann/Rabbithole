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
})
