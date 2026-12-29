import { VolumeMode } from '@/interfaces/player/VolumeMode'

/** The loudness (LUFS) each mode brings songs to. A loud modern song is about -7, an old or quiet one about -20 */
const TARGETS: Record<VolumeMode, number | null> = { Off: null, Quiet: -19, Normal: -14, Loud: -11 }

/** Turning a very quiet song up further mostly brings up its hiss */
const MAX_BOOST_DB = 12

/** Null when levelling is off */
export const targetLoudness = (mode: VolumeMode): number | null => TARGETS[mode]

/**
 * How many dB to turn a song up (or down, when negative) to reach the mode's loudness. 0 while its loudness isn't
 * known. The car works its own out the same way (SongLeveller.gainDb): change both together
 */
export const songGainDb = (loudnessLufs: number | null | undefined, mode: VolumeMode): number => {
  const target = TARGETS[mode]

  if (target === null || loudnessLufs === null || loudnessLufs === undefined) {
    return 0
  }

  return Math.min(MAX_BOOST_DB, target - loudnessLufs)
}

/** A gain in dB as what the audio is multiplied by */
export const gainFactor = (gainDb: number) => 10 ** (gainDb / 20)
