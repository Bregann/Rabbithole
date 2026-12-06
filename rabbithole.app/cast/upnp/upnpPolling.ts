/** How often a UPnP renderer is asked what it's doing (they don't push it without an event subscription server) */
export const POLL_INTERVAL_MS = 1000

/** Polls that fail in a row before the renderer is taken to be gone (switched off, or off the network) */
export const LOST_AFTER_FAILURES = 5

/**
 * Runs `poll` every second while not already running one; after several failures in a row calls `onLost` once
 * and stops. Returns the function that stops polling
 */
export function startPolling(poll: () => Promise<void>, onLost: () => void): () => void {
  let busy = false
  let failures = 0
  let stopped = false

  const timer = setInterval(() => {
    if (busy || stopped) {
      return
    }

    busy = true
    poll()
      .then(() => {
        failures = 0
      })
      .catch(() => {
        failures++

        if (failures >= LOST_AFTER_FAILURES && !stopped) {
          stopped = true
          clearInterval(timer)
          onLost()
        }
      })
      .finally(() => {
        busy = false
      })
  }, POLL_INTERVAL_MS)

  return () => {
    stopped = true
    clearInterval(timer)
  }
}
