import { CastChannel, CastPayload, MEDIA_NAMESPACE } from '@/cast/chromecast/desktop/castChannel'
import { CastIdleReason, CastMediaClient, CastMediaStatus, CastPlayerState, CastQueueItem } from '@/interfaces/cast/CastMediaClient'

const PROGRESS_INTERVAL_MS = 500

/** A queue item in the Cast media protocol's own JSON */
const toProtocolItem = (item: CastQueueItem) => {
  const media = {
    contentId: item.contentUrl,
    contentUrl: item.contentUrl,
    contentType: item.contentType,
    streamType: 'BUFFERED',
    duration: item.durationSeconds,
    // 3 is MUSIC_TRACK
    metadata: {
      metadataType: 3,
      title: item.title,
      artist: item.artist,
      albumName: item.album,
      images: item.imageUrl !== null ? [{ url: item.imageUrl }] : [],
    },
    customData: item.customData,
  }

  // Start fetching the next song before this one ends, so they run on without a gap
  return { media, autoplay: true, preloadTime: 10, customData: item.customData }
}

interface RawQueueItem {
  itemId?: number
  customData?: Record<string, unknown>
  media?: { duration?: number, customData?: Record<string, unknown> }
}

interface RawMediaStatus {
  mediaSessionId?: number
  playerState?: string
  idleReason?: string
  currentTime?: number
  playbackRate?: number
  currentItemId?: number
  items?: RawQueueItem[]
  media?: { duration?: number, customData?: Record<string, unknown> }
}

/**
 * The Cast media protocol spoken directly (the desktop app), for the Default Media Receiver: what the Cast SDKs do
 * on Android and in Chrome. Statuses don't always repeat the queue or the song's length, so the last ones known are
 * kept; progress is worked out between statuses from the last reported time.
 */
export function createProtocolMediaClient(channel: CastChannel, transportId: string): CastMediaClient {
  let mediaSessionId: number | null = null
  let latest: CastMediaStatus | null = null
  const customDataByItem = new Map<number, Record<string, unknown> | null>()
  const durationByItem = new Map<number, number>()
  let anchor = { seconds: 0, at: Date.now(), rate: 1, playing: false }
  const statusListeners = new Set<(_status: CastMediaStatus | null) => void>()
  const progressListeners = new Set<(_position: number, _duration: number) => void>()
  let progressTimer: ReturnType<typeof setInterval> | null = null

  const toStatus = (raw: RawMediaStatus): CastMediaStatus => {
    if (raw.items !== undefined) {
      customDataByItem.clear()

      for (const item of raw.items) {
        if (item.itemId !== undefined) {
          customDataByItem.set(item.itemId, item.customData ?? item.media?.customData ?? null)

          if (item.media?.duration !== undefined) {
            durationByItem.set(item.itemId, item.media.duration)
          }
        }
      }
    }

    const currentItemId = raw.currentItemId ?? null

    if (currentItemId !== null && raw.media?.duration !== undefined) {
      durationByItem.set(currentItemId, raw.media.duration)
    }

    return {
      playerState: (raw.playerState ?? 'IDLE') as CastPlayerState,
      idleReason: (raw.idleReason ?? null) as CastIdleReason | null,
      currentItemId,
      items: [...customDataByItem].map(([itemId, customData]) => ({ itemId, customData })),
    }
  }

  const position = () => anchor.seconds + (anchor.playing ? ((Date.now() - anchor.at) / 1000) * anchor.rate : 0)
  const duration = () => (latest?.currentItemId != null ? durationByItem.get(latest.currentItemId) ?? 0 : 0)

  const handleStatus = (data: CastPayload) => {
    if (data.type !== 'MEDIA_STATUS') {
      return
    }

    const raw = (data.status as RawMediaStatus[] | undefined)?.[0]

    if (raw === undefined) {
      mediaSessionId = null
      latest = null
      statusListeners.forEach((listener) => listener(null))
      return
    }

    mediaSessionId = raw.mediaSessionId ?? mediaSessionId
    latest = toStatus(raw)

    if (raw.currentTime !== undefined) {
      anchor = { seconds: raw.currentTime, at: Date.now(), rate: raw.playbackRate ?? 1, playing: latest.playerState === 'PLAYING' }
    } else {
      anchor = { seconds: position(), at: Date.now(), rate: anchor.rate, playing: latest.playerState === 'PLAYING' }
    }

    statusListeners.forEach((listener) => listener(latest))
  }

  channel.onMessage(MEDIA_NAMESPACE, handleStatus)

  const command = async (data: CastPayload) => {
    const reply = await channel.request(transportId, MEDIA_NAMESPACE, data)
    handleStatus(reply)
  }

  /** A command for the loaded media; nothing to do when nothing's loaded */
  const mediaCommand = async (type: string, extra: CastPayload = {}) => {
    if (mediaSessionId !== null) {
      await command({ type, mediaSessionId, ...extra })
    }
  }

  return {
    getStatus: async () => {
      await command({ type: 'GET_STATUS' })
      return latest
    },
    load: async (items, startSeconds, autoplay, repeatMode) => {
      const queueItems = items.map(toProtocolItem)
      await command({
        type: 'LOAD',
        media: queueItems[0].media,
        autoplay,
        currentTime: startSeconds,
        queueData: { items: queueItems, startIndex: 0, repeatMode },
      })
    },
    append: (items) => mediaCommand('QUEUE_INSERT', { items: items.map(toProtocolItem) }),
    play: () => mediaCommand('PLAY'),
    pause: () => mediaCommand('PAUSE'),
    seek: (seconds) => mediaCommand('SEEK', { currentTime: seconds }),
    stop: () => mediaCommand('STOP'),
    onStatus: (listener) => {
      statusListeners.add(listener)
      return () => {
        statusListeners.delete(listener)
      }
    },
    onProgress: (listener) => {
      progressListeners.add(listener)
      progressTimer ??= setInterval(() => {
        if (latest !== null) {
          progressListeners.forEach((each) => each(position(), duration()))
        }
      }, PROGRESS_INTERVAL_MS)

      return () => {
        progressListeners.delete(listener)

        if (progressListeners.size === 0 && progressTimer !== null) {
          clearInterval(progressTimer)
          progressTimer = null
        }
      }
    },
  }
}
