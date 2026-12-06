import { LocalNetwork, SsdpResponse } from '@/interfaces/cast/LocalNetwork'

/** Devices only answer a search while it runs, so the picker searches again every few seconds while it's open */
export const SEARCH_EVERY_MS = 8000

/** How long each search listens for replies (devices answer within the MX of 2 seconds) */
export const SEARCH_TIMEOUT_MS = 2500

/**
 * Searches now and again every few seconds until stopped, handing each search's replies to `onReplies`
 * (awaited, so a slow handler doesn't overlap the next search). Returns the function that stops searching
 */
export function repeatSearch(
  network: LocalNetwork,
  searchTargets: string[],
  onReplies: (_replies: SsdpResponse[]) => Promise<void>,
): () => void {
  let stopped = false
  let timer: ReturnType<typeof setTimeout> | null = null

  const search = async () => {
    try {
      const replies = await network.search(searchTargets, SEARCH_TIMEOUT_MS)

      if (!stopped) {
        await onReplies(replies)
      }
    } catch {
      // A failed search (e.g. Wi-Fi off) just finds nothing this time
    }

    if (!stopped) {
      timer = setTimeout(() => void search(), SEARCH_EVERY_MS)
    }
  }

  void search()

  return () => {
    stopped = true

    if (timer !== null) {
      clearTimeout(timer)
    }
  }
}
