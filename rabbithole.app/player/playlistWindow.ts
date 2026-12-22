import type { SongItem } from '@/interfaces/api/shared/SongItem'
import type { RepeatMode } from '@/interfaces/player/RepeatMode'

/** Songs kept before and after the current one, so previous and the next few songs work without JavaScript */
export const WINDOW_BEHIND = 1
export const WINDOW_AHEAD = 3

export interface PlaylistWindowEntry {
  /** Song id plus how many times that song came earlier in the window, so repeats of a song stay apart */
  key: string
  queueIndex: number
  song: SongItem
}

export interface PlaylistWindow {
  entries: PlaylistWindowEntry[]
  /** Position of the current song within entries */
  currentIndex: number
  /** True when the window is the whole queue, so the engine can loop it for repeat all */
  coversQueue: boolean
}

const EMPTY_WINDOW: PlaylistWindow = { entries: [], currentIndex: -1, coversQueue: false }

/**
 * The slice of the queue the audio engine holds: the current song, one before it and `ahead` after it (a speaker
 * asks for more, see AudioEngine.lookAhead). With repeat all it wraps around the end of the queue, but never holds
 * the same queue position twice.
 */
export function buildPlaylistWindow(queue: SongItem[], index: number, repeat: RepeatMode, ahead = WINDOW_AHEAD): PlaylistWindow {
  if (index < 0 || index >= queue.length) {
    return EMPTY_WINDOW
  }

  const wraps = repeat === 'all'
  const behind = wraps ? Math.min(WINDOW_BEHIND, queue.length - 1) : Math.min(WINDOW_BEHIND, index)
  const after = wraps
    ? Math.min(ahead, queue.length - 1 - behind)
    : Math.min(ahead, queue.length - 1 - index)

  const seen = new Map<string, number>()
  const entries: PlaylistWindowEntry[] = []

  for (let offset = -behind; offset <= after; offset++) {
    const queueIndex = (index + offset + queue.length) % queue.length
    const song = queue[queueIndex]
    const occurrence = seen.get(song.id) ?? 0
    seen.set(song.id, occurrence + 1)
    entries.push({ key: `${song.id}#${occurrence}`, queueIndex, song })
  }

  return { entries, currentIndex: behind, coversQueue: entries.length === queue.length }
}
