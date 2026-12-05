
/** Scrobble once half the song (or four minutes) has been heard, as Last.fm and ListenBrainz expect */
const scrobbleThresholdSeconds = (durationSeconds: number): number =>
  Math.min(240, Math.max(1, durationSeconds / 2))

/** How much of the current song has actually been listened to, for scrobbling */
export interface ScrobbleTracker {
  songId: string | null
  durationSeconds: number
  lastPosition: number
  listenedSeconds: number
  submitted: boolean
  nowPlayingSent: boolean
}

export type TrackerOutcome = 'submit' | 'restarted' | null

export const emptyTracker = (): ScrobbleTracker =>
  ({ songId: null, durationSeconds: 0, lastPosition: 0, listenedSeconds: 0, submitted: false, nowPlayingSent: false })

export const startTracker = (songId: string, durationSeconds: number, startPosition: number): ScrobbleTracker =>
  ({ songId, durationSeconds, lastPosition: startPosition, listenedSeconds: 0, submitted: false, nowPlayingSent: false })

// A jump from the last few seconds back to the start is the song repeating (repeat one), not a seek
const RESTART_FROM_END_SECONDS = 5
const RESTART_TO_START_SECONDS = 2

/**
 * Feeds a progress update into the tracker. Only normal playback counts as listening; jumps are seeks.
 * Returns 'submit' once the listen counts as a scrobble, 'restarted' when the song started again by itself.
 */
export function advanceTracker(tracker: ScrobbleTracker, position: number): TrackerOutcome {
  if (tracker.songId === null) {
    return null
  }

  const restarted = position < RESTART_TO_START_SECONDS
    && tracker.durationSeconds > 0
    && tracker.lastPosition > tracker.durationSeconds - RESTART_FROM_END_SECONDS

  if (restarted) {
    Object.assign(tracker, startTracker(tracker.songId, tracker.durationSeconds, position))
    return 'restarted'
  }

  const delta = position - tracker.lastPosition
  tracker.lastPosition = position

  if (tracker.submitted) {
    return null
  }

  if (delta > 0 && delta < 2) {
    tracker.listenedSeconds += delta
  }

  if (tracker.listenedSeconds >= scrobbleThresholdSeconds(tracker.durationSeconds)) {
    tracker.submitted = true
    return 'submit'
  }

  return null
}
