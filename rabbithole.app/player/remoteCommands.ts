// The native playback service runs outside React; it forwards next/previous here for the audio engine
type Listener = () => void

const nextListeners = new Set<Listener>()
const previousListeners = new Set<Listener>()

const subscribe = (listeners: Set<Listener>, listener: Listener) => {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export const remoteCommands = {
  emitNext: () => nextListeners.forEach((listener) => listener()),
  emitPrevious: () => previousListeners.forEach((listener) => listener()),
  onNext: (listener: Listener) => subscribe(nextListeners, listener),
  onPrevious: (listener: Listener) => subscribe(previousListeners, listener),
}
