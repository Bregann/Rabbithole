import { CastSenderSdk, ChromeCastMedia, ChromeCastSession } from '@/cast/chromecast/web/castSenderSdk'
import { CastIdleReason, CastMediaClient, CastMediaStatus, CastPlayerState, CastQueueItem } from '@/interfaces/cast/CastMediaClient'

const PROGRESS_INTERVAL_MS = 500

/**
 * Chrome: the Cast sender SDK's media session. Each load makes a new one, so updates are followed on whichever
 * is current.
 */
export function createWebMediaClient(sdk: CastSenderSdk, session: ChromeCastSession): CastMediaClient {
  const { chrome } = sdk
  const statusListeners = new Set<(_status: CastMediaStatus | null) => void>()
  const progressListeners = new Set<(_position: number, _duration: number) => void>()
  let progressTimer: ReturnType<typeof setInterval> | null = null
  let watched: ChromeCastMedia | null = null

  const toQueueItem = (item: CastQueueItem) => {
    const media = new chrome.media.MediaInfo(item.contentUrl, item.contentType)
    media.contentUrl = item.contentUrl
    media.streamType = chrome.media.StreamType.BUFFERED
    media.duration = item.durationSeconds
    media.customData = item.customData
    media.metadata = new chrome.media.MusicTrackMediaMetadata()
    media.metadata.title = item.title
    media.metadata.artist = item.artist
    media.metadata.albumName = item.album
    media.metadata.images = item.imageUrl !== null ? [new chrome.Image(item.imageUrl)] : []

    const queueItem = new chrome.media.QueueItem(media)
    queueItem.autoplay = true
    // Start fetching the next song before this one ends, so they run on without a gap
    queueItem.preloadTime = 10
    queueItem.customData = item.customData
    return queueItem
  }

  const toStatus = (media: ChromeCastMedia | null): CastMediaStatus | null => media === null ? null : {
    playerState: media.playerState as CastPlayerState,
    idleReason: (media.idleReason ?? null) as CastIdleReason | null,
    currentItemId: media.currentItemId ?? null,
    items: (media.items ?? []).map((item) => ({ itemId: item.itemId, customData: item.customData ?? item.media?.customData ?? null })),
  }

  const onUpdate = () => {
    const status = toStatus(session.getMediaSession())
    statusListeners.forEach((listener) => listener(status))
  }

  /** Follows the current media session (a load replaces it) */
  const follow = (media: ChromeCastMedia | null) => {
    if (media === watched) {
      return
    }

    watched?.removeUpdateListener(onUpdate)
    watched = media
    watched?.addUpdateListener(onUpdate)
    onUpdate()
  }

  const onMediaSession = (event: { mediaSession?: ChromeCastMedia }) => follow(event.mediaSession ?? null)
  session.addEventListener(sdk.framework.SessionEventType.MEDIA_SESSION, onMediaSession)
  follow(session.getMediaSession())

  /** Runs a callback-style command on the current media; nothing to do when nothing's loaded */
  const onMedia = (run: (_media: ChromeCastMedia, _done: () => void, _failed: (_error: unknown) => void) => void) =>
    new Promise<void>((resolve, reject) => {
      const media = session.getMediaSession()

      if (media === null) {
        resolve()
        return
      }

      run(media, resolve, reject)
    })

  return {
    getStatus: async () => toStatus(session.getMediaSession()),
    load: async (items, startSeconds, autoplay, repeatMode) => {
      const queueItems = items.map(toQueueItem)
      const request = new chrome.media.LoadRequest(queueItems[0].media)
      request.autoplay = autoplay
      request.currentTime = startSeconds
      request.queueData = new chrome.media.QueueData(undefined, undefined, undefined, repeatMode, queueItems, 0)

      const error = await session.loadMedia(request)

      if (error !== undefined && error !== null) {
        throw new Error(`The speaker refused the songs (${String(error)})`)
      }

      follow(session.getMediaSession())
    },
    append: (items) => onMedia((media, done, failed) =>
      media.queueInsertItems(new chrome.media.QueueInsertItemsRequest(items.map(toQueueItem)), done, failed)),
    play: () => onMedia((media, done, failed) => media.play(null, done, failed)),
    pause: () => onMedia((media, done, failed) => media.pause(null, done, failed)),
    seek: (seconds) => onMedia((media, done, failed) => {
      const request = new chrome.media.SeekRequest()
      request.currentTime = seconds
      media.seek(request, done, failed)
    }),
    stop: () => onMedia((media, done, failed) => media.stop(null, done, failed)),
    onStatus: (listener) => {
      statusListeners.add(listener)
      return () => {
        statusListeners.delete(listener)

        if (statusListeners.size === 0) {
          watched?.removeUpdateListener(onUpdate)
          watched = null
          session.removeEventListener(sdk.framework.SessionEventType.MEDIA_SESSION, onMediaSession)
        }
      }
    },
    onProgress: (listener) => {
      progressListeners.add(listener)
      progressTimer ??= setInterval(() => {
        const media = session.getMediaSession()

        if (media !== null) {
          progressListeners.forEach((each) => each(media.getEstimatedTime(), media.media?.duration ?? 0))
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
