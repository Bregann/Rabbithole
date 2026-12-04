/** One track as the audio engine needs it */
export interface AudioEngineTrack {
  id: string
  url: string
  headers?: Record<string, string>
  title: string
  artist: string
  album: string
  artworkUrl: string | null
  durationSeconds: number
}

export interface AudioEngineEvents {
  onProgress: (_positionSeconds: number, _durationSeconds: number, _bufferedSeconds: number) => void
  onStateChange: (_isPlaying: boolean, _isBuffering: boolean) => void
  onEnded: () => void
  onError: (_message: string) => void
  /** Media keys, the lock screen and notification controls */
  onRemoteNext: () => void
  onRemotePrevious: () => void
}

/**
 * Plays one track at a time; the player context owns the queue. Implemented by
 * player/audioEngine.web.ts (<audio> + Media Session) and player/audioEngine.native.ts (react-native-track-player).
 */
export interface AudioEngine {
  setEvents: (_events: AudioEngineEvents) => void
  load: (_track: AudioEngineTrack, _startSeconds: number, _autoplay: boolean) => Promise<void>
  play: () => Promise<void>
  pause: () => Promise<void>
  seek: (_seconds: number) => Promise<void>
  setVolume: (_volume: number) => Promise<void>
  stop: () => Promise<void>
}
