import { AudioEngineEvents, AudioEngineTrack } from '@/interfaces/AudioEngine'

/** What identifies a song on a speaker: the playlist entry at a quality (a new quality needs new links) */
export const itemIdOf = (track: AudioEngineTrack) => `${track.key}|${track.quality}`

export const SPEAKER_ERROR = "Couldn't play this song on the speaker"

/**
 * Turns a speaker's state into the player's isPlaying / isBuffering, reporting only changes. While it's buffering
 * the player shows playing if that's what was asked for. Returns whether it's playing
 */
export function createStateReporter(getEvents: () => AudioEngineEvents | null) {
  let wasPlaying = false
  let wasBuffering = false

  return (isPlaying: boolean, isBuffering: boolean, wantsToPlay: boolean) => {
    const playing = isPlaying || (isBuffering && wantsToPlay)

    if (playing !== wasPlaying || isBuffering !== wasBuffering) {
      wasPlaying = playing
      wasBuffering = isBuffering
      getEvents()?.onStateChange(playing, isBuffering)
    }

    return playing
  }
}
