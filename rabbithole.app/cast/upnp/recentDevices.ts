import type { CastDevice } from '@/interfaces/cast/CastDevice'

/**
 * How long a device stays listed after it last answered a search: three searches. A speaker can miss one search's
 * replies (UDP drops them, or it's busy), and the picker shouldn't drop it and bring it back each time
 */
export const FORGET_AFTER_MS = 30000

/**
 * Remembers the devices that answered recent searches, so each search adds to the list rather than replacing it.
 * A device found again is updated in place (e.g. a Sonos group renamed as rooms join it)
 */
export function createRecentDevices<TFound extends { device: CastDevice }>(now: () => number = Date.now) {
  const seen = new Map<string, { found: TFound, at: number }>()

  return {
    /** Takes one search's devices and returns every device seen in the last FORGET_AFTER_MS */
    update: (found: TFound[]): TFound[] => {
      const time = now()
      found.forEach((each) => seen.set(each.device.id, { found: each, at: time }))

      for (const [id, entry] of seen) {
        if (time - entry.at > FORGET_AFTER_MS) {
          seen.delete(id)
        }
      }

      return [...seen.values()].map((entry) => entry.found)
    },
  }
}
