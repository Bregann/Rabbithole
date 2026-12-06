/** The Cast media protocol's player states, as the receiver reports them */
export type CastPlayerState = 'IDLE' | 'PLAYING' | 'PAUSED' | 'BUFFERING' | 'LOADING'

export type CastIdleReason = 'FINISHED' | 'CANCELLED' | 'INTERRUPTED' | 'ERROR'

export type CastRepeatMode = 'REPEAT_OFF' | 'REPEAT_SINGLE' | 'REPEAT_ALL'

/** A song to put in the receiver's queue */
export interface CastQueueItem {
  contentUrl: string
  contentType: string
  durationSeconds: number
  title: string
  artist: string
  album: string
  imageUrl: string | null
  /** Ours, echoed back in the receiver's status: which entry of the app's playlist the item is */
  customData: Record<string, string>
}

export interface CastQueueItemStatus {
  itemId: number
  customData: Record<string, unknown> | null
}

export interface CastMediaStatus {
  playerState: CastPlayerState
  idleReason: CastIdleReason | null
  currentItemId: number | null
  items: CastQueueItemStatus[]
}

/**
 * The media controls a Chromecast engine needs, over whichever Cast sender this platform has: the Google Cast SDK
 * on Android, the Cast protocol spoken directly by the desktop app, or the Cast SDK in Chrome.
 */
export interface CastMediaClient {
  /** The receiver's status now; null when nothing is loaded */
  getStatus: () => Promise<CastMediaStatus | null>
  load: (_items: CastQueueItem[], _startSeconds: number, _autoplay: boolean, _repeatMode: CastRepeatMode) => Promise<void>
  /** Adds songs to the end of the receiver's queue */
  append: (_items: CastQueueItem[]) => Promise<void>
  play: () => Promise<void>
  pause: () => Promise<void>
  seek: (_seconds: number) => Promise<void>
  stop: () => Promise<void>
  /** Returns the function that stops listening */
  onStatus: (_listener: (_status: CastMediaStatus | null) => void) => () => void
  /** Called about twice a second while something is loaded; returns the function that stops listening */
  onProgress: (_listener: (_positionSeconds: number, _durationSeconds: number) => void) => () => void
}
