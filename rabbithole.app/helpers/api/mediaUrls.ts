import { apiBaseUrl } from '@/helpers/api'
import { keychainHelper } from '@/helpers/auth'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'

// The API snaps cover sizes to these, so asking for one of them keeps the browser and image caches small
const COVER_SIZES = [64, 160, 300, 600]

const snapCoverSize = (size: number) => COVER_SIZES.find((candidate) => candidate >= size) ?? COVER_SIZES[COVER_SIZES.length - 1]

export const coverArtUrl = (coverArtId: string, size: number): string =>
  `${apiBaseUrl}/api/Library/GetCoverArt?coverArtId=${encodeURIComponent(coverArtId)}&size=${snapCoverSize(size)}`

export const streamUrl = (songId: string, quality: StreamQuality): string =>
  `${apiBaseUrl}/api/Player/Stream?songId=${encodeURIComponent(songId)}&quality=${quality}`

/** A 30 second Deezer preview, proxied by the API because Deezer's own links expire */
export const previewUrl = (deezerTrackId: number): string =>
  `${apiBaseUrl}/api/Graph/GetPreview?trackId=${deezerTrackId}`

/** The year's share image, drawn by the API: a 1080 by 1920 PNG */
export const wrapUpImageUrl = (year: number, timeZone: string): string =>
  `${apiBaseUrl}/api/WrapUp/GetShareImage?year=${year}&timeZone=${encodeURIComponent(timeZone)}`

/**
 * Android's native player sends no headers with a playlist's audio or the lock-screen artwork, so those URLs carry
 * the access token instead. The API accepts it only on the stream and cover art endpoints. Nothing to add on the web.
 */
export const withMediaToken = (url: string): string => {
  const token = keychainHelper.getCachedAccessToken()
  return token === null ? url : `${url}&access_token=${encodeURIComponent(token)}`
}

/**
 * Headers for media the app loads outside axios (images, audio). The web sends its cookies by itself,
 * so this is only ever set on Android and desktop.
 */
export const mediaHeaders = (): Record<string, string> | undefined => {
  const token = keychainHelper.getCachedAccessToken()
  return token === null ? undefined : { Authorization: `Bearer ${token}` }
}
