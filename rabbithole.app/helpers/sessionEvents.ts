// Lets the API client tell the auth context that the session has gone, without importing React
type Listener = () => void

const listeners = new Set<Listener>()

export const sessionEvents = {
  emitExpired: () => listeners.forEach((listener) => listener()),
  onExpired: (listener: Listener) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
