import { apiBaseUrl } from '@/helpers/apiBaseUrl'
import { keychainHelper } from '@/helpers/keychainHelper'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'

// The API snaps cover sizes to these, so asking for one of them keeps the browser and image caches small
const COVER_SIZES = [64, 160, 300, 600]

const snapCoverSize = (size: number) => COVER_SIZES.find((candidate) => candidate >= size) ?? COVER_SIZES[COVER_SIZES.length - 1]

export const coverArtUrl = (coverArtId: string, size: number): string =>
  `${apiBaseUrl}/api/Library/GetCoverArt?coverArtId=${encodeURIComponent(coverArtId)}&size=${snapCoverSize(size)}`

export const streamUrl = (songId: string, quality: StreamQuality): string =>
  `${apiBaseUrl}/api/Player/Stream?songId=${encodeURIComponent(songId)}&quality=${quality}`

/**
 * Headers for media the app loads outside axios (images, audio). The web sends its cookies by itself,
 * so this is only ever set on Android and desktop.
 */
export const mediaHeaders = (): Record<string, string> | undefined => {
  const token = keychainHelper.getCachedAccessToken()
  return token === null ? undefined : { Authorization: `Bearer ${token}` }
}
