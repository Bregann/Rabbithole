import { AudioPlaylist } from 'expo-audio'

/** Turns the song that's playing up or down so every song sounds about as loud */
export interface VolumeLeveller {
  /**
   * Plays each of the playlist's songs with its gain in dB (by URL; 0 when it isn't there) on top of the volume, 0 to 1.
   * Called again whenever the song, the gains or the volume change. On Android the player then moves from one song's
   * gain to the next by itself, even with the screen off
   */
  apply: (_playlist: AudioPlaylist, _gains: Record<string, number>, _volume: number) => void
}
