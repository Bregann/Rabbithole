import { AudioEngineTrack } from '@/interfaces/AudioEngine'

/** What a cast link streams: Original sends the file as it is; every other quality is transcoded to MP3 */
export const castContentType = (track: AudioEngineTrack): string =>
  track.quality === 'Original' ? track.contentType ?? 'audio/mpeg' : 'audio/mpeg'
