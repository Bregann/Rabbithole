import { MediaKind } from '@/interfaces/api/enums/MediaKind'

/** Save the place at least this often while it plays, so another device can pick it up */
const SAVE_EVERY_SECONDS = 15
// A small step back is the player settling after a seek or a buffer, not the listener going back
const BACKWARD_TOLERANCE_SECONDS = 2

/**
 * Where the listener is in the current podcast episode or audiobook part, and what was last saved, so their place
 * follows them
 */
export interface SpokenProgressTracker {
  mediaId: string | null
  /** Which kind of place it is, so it's saved to the right endpoint */
  kind: MediaKind | null
  position: number
  savedPosition: number
}

export const emptySpokenTracker = (): SpokenProgressTracker => ({ mediaId: null, kind: null, position: 0, savedPosition: 0 })

export const startSpokenTracker = (mediaId: string, kind: MediaKind, startPosition: number): SpokenProgressTracker =>
  ({ mediaId, kind, position: startPosition, savedPosition: startPosition })

/**
 * Feeds a progress update into the tracker. A jump back that isn't a seek (seeks go through moveSpokenTracker) is
 * the next track's first update arriving before the player has moved on, so it's ignored rather than saved as this
 * track's place. Returns true when it's time to save.
 */
export function advanceSpokenTracker(tracker: SpokenProgressTracker, position: number): boolean {
  if (tracker.mediaId === null || position < tracker.position - BACKWARD_TOLERANCE_SECONDS) {
    return false
  }

  tracker.position = position
  return Math.abs(position - tracker.savedPosition) >= SAVE_EVERY_SECONDS
}

/** The listener sought to a position */
export function moveSpokenTracker(tracker: SpokenProgressTracker, position: number) {
  if (tracker.mediaId !== null) {
    tracker.position = position
  }
}

/** True when the tracker has a place that hasn't been saved yet */
export const hasUnsavedProgress = (tracker: SpokenProgressTracker): boolean =>
  tracker.mediaId !== null && Math.floor(tracker.position) !== Math.floor(tracker.savedPosition)
