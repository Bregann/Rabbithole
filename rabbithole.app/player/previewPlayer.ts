import { AudioPlayer, AudioStatus, createAudioPlayer } from 'expo-audio'

type Listener = (_playingId: number | null) => void

let player: AudioPlayer | null = null
let playingId: number | null = null
let statusSubscription: { remove: () => void } | null = null
const listeners = new Set<Listener>()

const setPlaying = (id: number | null) => {
  playingId = id
  listeners.forEach((listener) => listener(id))
}

const release = () => {
  statusSubscription?.remove()
  statusSubscription = null
  player?.remove()
  player = null
}

/**
 * Plays 30 second Deezer previews for artists the library doesn't have. It is separate from the main player so a
 * preview never touches the queue; the hook that uses it pauses the main player first.
 */
export const previewPlayer = {
  current: (): number | null => playingId,
  play: (id: number, url: string, headers?: Record<string, string>) => {
    release()
    player = createAudioPlayer({ uri: url, headers })
    statusSubscription = player.addListener('playbackStatusUpdate', (status: AudioStatus) => {
      if (status.didJustFinish) {
        release()
        setPlaying(null)
      }
    })
    player.play()
    setPlaying(id)
  },
  stop: () => {
    if (player === null && playingId === null) {
      return
    }

    release()
    setPlaying(null)
  },
  subscribe: (listener: Listener) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
