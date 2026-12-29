import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'

/** One entry in the engine's playlist */
export interface AudioEngineTrack {
  /** Identifies the entry: a track with the same key is the same entry, so it is left alone */
  key: string
  songId: string
  coverArtId: string | null
  /** The original file's MIME type, which a cast engine passes on to the speaker */
  contentType: string | null
  /** The quality chosen on this device, which a cast engine streams at too */
  quality: StreamQuality
  /**
   * Where this device plays it from: a cached copy, or the stream with the access token on Android (see
   * withMediaToken), so a refreshed token changes it. Cast engines fetch their own links instead
   */
  url: string
  title: string
  artist: string
  album: string
  artworkUrl: string | null
  durationSeconds: number
  /** How many dB to turn it up (or down) for volume levelling. Cast engines ignore it: speakers play songs as they are */
  gainDb: number
}

/** 'all' only when the playlist holds the whole queue, so looping it is the same as looping the queue */
export type AudioEngineLoop = 'none' | 'one' | 'all'

export interface AudioEngineEvents {
  onProgress: (_positionSeconds: number, _durationSeconds: number) => void
  onStateChange: (_isPlaying: boolean, _isBuffering: boolean) => void
  /** The engine moved to another track by itself: a song ended, or next/previous on the lock screen or media keys */
  onTrackChange: (_key: string) => void
  /** The last track in the playlist finished */
  onEnded: () => void
  /** Something went wrong (a command the engine couldn't carry out); the player shows it and stops */
  onError: (_message: string) => void
  /** The current track itself couldn't be played (a speaker couldn't open it); the player moves on to the next */
  onTrackError: (_message: string) => void
}

/**
 * Plays a short playlist (the songs around the current one) so the next song starts natively, even with the
 * screen off. The player context owns the queue and keeps this playlist in step with it.
 * Implemented by player/audioEngine.ts on expo-audio, for the web and Android alike, and by each cast engine.
 * player/activeEngine.ts holds the one in use.
 */
export interface AudioEngine {
  /**
   * How many tracks after the current one this engine wants in its playlist (WINDOW_AHEAD when not given). A speaker
   * asks for more, so it keeps playing on by itself while the app is asleep in the background
   */
  lookAhead?: number
  setEvents: (_events: AudioEngineEvents) => void
  /**
   * Makes the playlist hold exactly these tracks, with tracks[currentIndex] current. Tracks that are already there
   * stay, so the song that's playing carries on when it is still the current one.
   */
  setTracks: (_tracks: AudioEngineTrack[], _currentIndex: number) => void
  setLoop: (_loop: AudioEngineLoop) => void
  play: () => void
  pause: () => void
  seek: (_seconds: number) => void
  setVolume: (_volume: number) => void
  /** 1 is normal speed. Cast engines ignore it: speakers play at normal speed */
  setRate: (_rate: number) => void
  stop: () => void
}
