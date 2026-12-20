import { onlineManager } from '@tanstack/react-query'

/**
 * Whether the API can be reached, as the last request found: offline once a request gets no answer (no connection, or
 * the proxy saying the API is down; not a timeout, which is usually one slow endpoint), online again as soon as one gets
 * through. Pages use it to show what's downloaded in place of what needs the server
 */

let offline = false
const listeners = new Set<() => void>()

export const connectionStatus = {
  isOffline: (): boolean => offline,
  setOffline: (value: boolean) => {
    if (offline !== value) {
      offline = value
      listeners.forEach((listener) => listener())
    }
  },
  subscribe: (listener: () => void) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}

// The browser says when the connection drops, before any request fails (Android has no such signal, so there the first
// failed request says it). Coming back is left to a request getting through: a connection doesn't mean the server answers
onlineManager.subscribe((online) => {
  if (!online) {
    connectionStatus.setOffline(true)
  }
})
