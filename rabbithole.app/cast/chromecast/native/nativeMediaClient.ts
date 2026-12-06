import { CastIdleReason, CastMediaClient, CastMediaStatus, CastPlayerState, CastQueueItem, CastRepeatMode } from '@/interfaces/cast/CastMediaClient'
import { MediaQueueItem, MediaRepeatMode, MediaStatus, MediaStreamType, RemoteMediaClient } from 'react-native-google-cast'

const PROGRESS_INTERVAL_SECONDS = 0.5

const REPEAT_MODES: Record<CastRepeatMode, MediaRepeatMode> = {
  REPEAT_OFF: MediaRepeatMode.OFF,
  REPEAT_SINGLE: MediaRepeatMode.SINGLE,
  REPEAT_ALL: MediaRepeatMode.ALL,
}

const toQueueItem = (item: CastQueueItem): MediaQueueItem => ({
  mediaInfo: {
    contentUrl: item.contentUrl,
    contentType: item.contentType,
    streamType: MediaStreamType.BUFFERED,
    streamDuration: item.durationSeconds,
    metadata: {
      type: 'musicTrack',
      title: item.title,
      artist: item.artist,
      albumTitle: item.album,
      images: item.imageUrl !== null ? [{ url: item.imageUrl }] : [],
    },
  },
  customData: item.customData,
  autoplay: true,
  // Start fetching the next song before this one ends, so they run on without a gap
  preloadTime: 10,
})

// The SDK's enums are the protocol's values in lower case
const toStatus = (status: MediaStatus | null): CastMediaStatus | null => status === null ? null : {
  playerState: (status.playerState ?? 'idle').toUpperCase() as CastPlayerState,
  idleReason: status.idleReason !== undefined && status.idleReason !== null ? status.idleReason.toUpperCase() as CastIdleReason : null,
  currentItemId: status.currentItemId ?? null,
  items: status.queueItems.map((item) => ({ itemId: item.itemId ?? -1, customData: (item.customData as Record<string, unknown> | undefined) ?? null })),
}

/** Android: the Google Cast SDK's media client */
export function createNativeMediaClient(client: RemoteMediaClient): CastMediaClient {
  return {
    getStatus: () => client.getMediaStatus().then(toStatus),
    load: async (items, startSeconds, autoplay, repeatMode) => {
      await client.loadMedia({
        autoplay,
        startTime: startSeconds,
        queueData: { items: items.map(toQueueItem), startIndex: 0, repeatMode: REPEAT_MODES[repeatMode] },
      })
    },
    append: (items) => client.queueInsertItems(items.map(toQueueItem)),
    play: () => client.play(),
    pause: () => client.pause(),
    seek: async (seconds) => {
      await client.seek({ position: seconds })
    },
    stop: () => client.stop(),
    onStatus: (listener) => {
      const subscription = client.onMediaStatusUpdated((status) => listener(toStatus(status)))
      return () => subscription.remove()
    },
    onProgress: (listener) => {
      const subscription = client.onMediaProgressUpdated(listener, PROGRESS_INTERVAL_SECONDS)
      return () => subscription.remove()
    },
  }
}
