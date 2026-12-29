import { beforeEach, describe, expect, it, vi } from 'vitest'
import { CastPayload } from '@/cast/chromecast/desktop/castChannel'
import { createProtocolMediaClient } from '@/cast/chromecast/desktop/protocolMediaClient'
import { createChromecastEngine, SPEAKER_LOOK_AHEAD } from '@/cast/chromecast/chromecastEngine'
import { AudioEngineEvents, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { CastMediaClient, CastMediaStatus, CastQueueItem } from '@/interfaces/cast/CastMediaClient'

// Signed links are about 300 characters; these are longer, so the size check has room to spare
const longLink = (kind: string, id: string) => `https://rabbitholeapi.example.com/api/Player/${kind}?token=${id.padEnd(340, 'x')}`

vi.mock('@/helpers/api/castLinks', () => ({
  fetchCastLinks: async (songs: { songId: string }[]) =>
    songs.map((song) => ({ songId: song.songId, streamUrl: longLink('CastStream', song.songId), coverArtUrl: longLink('CastCoverArt', song.songId) })),
}))

const track = (n: number): AudioEngineTrack => ({
  key: `song-${n}#0`,
  songId: `song-${n}`,
  coverArtId: `cover-${n}`,
  contentType: 'audio/flac',
  quality: 'Original',
  url: '',
  title: `A song with a fairly long title, number ${n} (Remastered Deluxe Edition)`,
  artist: 'An artist with a long name and a featured artist',
  album: 'An album with a long name (Expanded Edition)',
  artworkUrl: null,
  durationSeconds: 240,
  gainDb: 0,
})

const flush = () => new Promise((resolve) => setTimeout(resolve, 0))

function fakeClient(initial: CastMediaStatus | null = null) {
  let statusListener: (_status: CastMediaStatus | null) => void = () => {}
  const loads: CastQueueItem[][] = []

  const client: CastMediaClient = {
    getStatus: async () => initial,
    load: async (items) => {
      loads.push(items)
    },
    append: async () => {},
    play: async () => {},
    pause: async () => {},
    seek: async () => {},
    stop: async () => {},
    onStatus: (listener) => {
      statusListener = listener
      return () => {}
    },
    onProgress: () => () => {},
  }

  return { client, loads, sendStatus: (status: CastMediaStatus | null) => statusListener(status) }
}

function fakeEvents() {
  return {
    onProgress: vi.fn(),
    onStateChange: vi.fn(),
    onTrackChange: vi.fn(),
    onEnded: vi.fn(),
    onError: vi.fn(),
    onTrackError: vi.fn(),
  } satisfies AudioEngineEvents
}

const failed = (itemId: number): CastMediaStatus => ({ playerState: 'IDLE', idleReason: 'ERROR', currentItemId: itemId, items: [] })

describe('createChromecastEngine', () => {
  let events: ReturnType<typeof fakeEvents>

  beforeEach(() => {
    events = fakeEvents()
  })

  it('asks for a long run of songs, so the speaker plays on while the app is asleep', () => {
    const engine = createChromecastEngine(fakeClient().client)

    expect(engine.lookAhead).toBe(SPEAKER_LOOK_AHEAD)
    expect(SPEAKER_LOOK_AHEAD).toBeGreaterThanOrEqual(20)
  })

  it('loads every song it is given into the speaker', async () => {
    const fake = fakeClient()
    const engine = createChromecastEngine(fake.client)
    engine.setEvents(events)

    engine.setTracks(Array.from({ length: SPEAKER_LOOK_AHEAD + 1 }, (_, i) => track(i)), 0)
    await flush()

    expect(fake.loads).toHaveLength(1)
    expect(fake.loads[0]).toHaveLength(SPEAKER_LOOK_AHEAD + 1)
  })

  it('reports a song the speaker cannot play once, as a track error', async () => {
    const fake = fakeClient()
    const engine = createChromecastEngine(fake.client)
    engine.setEvents(events)
    await flush()

    fake.sendStatus(failed(4))
    fake.sendStatus(failed(4))

    expect(events.onTrackError).toHaveBeenCalledTimes(1)
    expect(events.onError).not.toHaveBeenCalled()
  })

  it('reports the next song that fails too', async () => {
    const fake = fakeClient()
    const engine = createChromecastEngine(fake.client)
    engine.setEvents(events)
    await flush()

    fake.sendStatus(failed(4))
    fake.sendStatus(failed(5))

    expect(events.onTrackError).toHaveBeenCalledTimes(2)
  })

  it('leaves a failure from before the session was picked up alone', async () => {
    const fake = fakeClient(failed(9))
    const engine = createChromecastEngine(fake.client)
    engine.setEvents(events)
    await flush()

    fake.sendStatus(failed(9))

    expect(events.onTrackError).not.toHaveBeenCalled()
  })
})

describe('a full speaker load', () => {
  it('fits in one Cast message (64 KB)', async () => {
    let sent: CastPayload | null = null
    const channel = {
      request: async (_destination: string, _namespace: string, data: CastPayload) => {
        sent = data
        return { type: 'MEDIA_STATUS', status: [] }
      },
      onMessage: () => () => {},
    }
    const client = createProtocolMediaClient(channel as never, 'transport-1')
    const engine = createChromecastEngine(client)
    engine.setEvents(fakeEvents())

    engine.setTracks(Array.from({ length: SPEAKER_LOOK_AHEAD + 1 }, (_, i) => track(i)), 0)
    await flush()

    expect(sent).not.toBeNull()
    expect(JSON.stringify({ ...sent!, requestId: 1 }).length).toBeLessThan(64 * 1024)
  })
})
