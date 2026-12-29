import { NativeModule, requireOptionalNativeModule } from 'expo'
import { AudioPlaylist } from 'expo-audio'

declare class VolumeLevelsModule extends NativeModule {
  /**
   * Plays each of the playlist's songs with its gain in dB (by URL) on top of the volume, 0 to 1. The gains are kept, so
   * the next song starts with its own even while the app is asleep
   */
  apply(_playlist: AudioPlaylist, _gains: Record<string, number>, _volume: number): Promise<void>
}

/** Null in a build made before this module was added (or on the web) */
export const volumeLevels = requireOptionalNativeModule<VolumeLevelsModule>('VolumeLevels')
