/** Save an episode's place at least this often while it plays, so another device can pick it up */
const SAVE_EVERY_SECONDS = 15
// A small step back is the player settling after a seek or a buffer, not the listener going back
const BACKWARD_TOLERANCE_SECONDS = 2

/** Where the listener is in the current podcast episode, and what was last saved, so progress follows them */
export interface EpisodeProgressTracker {
  episodeId: string | null
  position: number
  savedPosition: number
}

export const emptyEpisodeTracker = (): EpisodeProgressTracker => ({ episodeId: null, position: 0, savedPosition: 0 })

export const startEpisodeTracker = (episodeId: string, startPosition: number): EpisodeProgressTracker =>
  ({ episodeId, position: startPosition, savedPosition: startPosition })

/**
 * Feeds a progress update into the tracker. A jump back that isn't a seek (seeks go through moveEpisodeTracker) is
 * the next track's first update arriving before the player has moved on, so it's ignored rather than saved as this
 * episode's place. Returns true when it's time to save.
 */
export function advanceEpisodeTracker(tracker: EpisodeProgressTracker, position: number): boolean {
  if (tracker.episodeId === null || position < tracker.position - BACKWARD_TOLERANCE_SECONDS) {
    return false
  }

  tracker.position = position
  return Math.abs(position - tracker.savedPosition) >= SAVE_EVERY_SECONDS
}

/** The listener sought to a position */
export function moveEpisodeTracker(tracker: EpisodeProgressTracker, position: number) {
  if (tracker.episodeId !== null) {
    tracker.position = position
  }
}

/** True when the tracker has a place that hasn't been saved yet */
export const hasUnsavedProgress = (tracker: EpisodeProgressTracker): boolean =>
  tracker.episodeId !== null && Math.floor(tracker.position) !== Math.floor(tracker.savedPosition)
