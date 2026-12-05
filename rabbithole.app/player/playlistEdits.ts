export type PlaylistEdit<T> =
  | { type: 'skipTo', index: number }
  | { type: 'remove', index: number }
  | { type: 'insert', index: number, track: T }

/** Rebuild: the new current song isn't in the playlist yet, so start it afresh. Edit: apply these in order */
export type PlaylistPlan<T> = { kind: 'rebuild' } | { kind: 'edit', edits: PlaylistEdit<T>[] }

interface PlanInput<T> {
  current: T[]
  currentIndex: number
  next: T[]
  nextIndex: number
  /** Matches the current song by key alone, so a newly cached copy doesn't restart it */
  keyOf: (_track: T) => string
  /** Matches every other track; include anything that should replace it when it changes (its URL, headers) */
  identityOf: (_track: T) => string
}

const commonPrefix = (a: string[], b: string[]) => {
  let length = 0
  while (length < a.length && length < b.length && a[length] === b[length]) {
    length++
  }
  return length
}

const commonSuffix = (a: string[], b: string[]) => commonPrefix([...a].reverse(), [...b].reverse())

/**
 * The fewest playlist edits that turn `current` into `next` without touching the song that's playing:
 * move to the new current song if it's already loaded, then swap only the tracks around it that changed.
 */
export function planPlaylistEdits<T>({ current, currentIndex, next, nextIndex, keyOf, identityOf }: PlanInput<T>): PlaylistPlan<T> {
  if (next.length === 0 || nextIndex < 0) {
    return { kind: 'rebuild' }
  }

  const target = current.findIndex((track) => keyOf(track) === keyOf(next[nextIndex]))

  if (target < 0) {
    return { kind: 'rebuild' }
  }

  const edits: PlaylistEdit<T>[] = []

  if (target !== currentIndex) {
    edits.push({ type: 'skipTo', index: target })
  }

  // Before the current song: keep what matches next to it, replace the rest
  const oldBefore = current.slice(0, target).map(identityOf)
  const newBefore = next.slice(0, nextIndex)
  const keptBefore = commonSuffix(oldBefore, newBefore.map(identityOf))

  for (let i = 0; i < oldBefore.length - keptBefore; i++) {
    edits.push({ type: 'remove', index: 0 })
  }

  newBefore.slice(0, newBefore.length - keptBefore).forEach((track, i) => edits.push({ type: 'insert', index: i, track }))

  // After the current song: keep what matches next to it, replace the rest
  const playing = nextIndex
  const oldAfter = current.slice(target + 1).map(identityOf)
  const newAfter = next.slice(nextIndex + 1)
  const keptAfter = commonPrefix(oldAfter, newAfter.map(identityOf))

  for (let i = oldAfter.length - 1; i >= keptAfter; i--) {
    edits.push({ type: 'remove', index: playing + 1 + i })
  }

  newAfter.slice(keptAfter).forEach((track, i) => edits.push({ type: 'insert', index: playing + 1 + keptAfter + i, track }))

  return { kind: 'edit', edits }
}
