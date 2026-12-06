import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { CastLinkItem, GetCastLinksDto } from '@/interfaces/api/player/GetCastLinksDto'
import { GetCastLinksRequest } from '@/interfaces/api/player/GetCastLinksRequest'

export interface CastLinkSong {
  songId: string
  coverArtId: string | null
}

/** Links are reused until an hour before they expire, so one never runs out while its song plays */
const REUSE_MARGIN_MS = 60 * 60 * 1000

const cache = new Map<string, { link: CastLinkItem, expiresAt: number }>()
const cacheKey = (songId: string, quality: StreamQuality) => `${songId}|${quality}`

/**
 * Signed links a speaker can play the songs from (see PlayerCastLinkService), in the same order. Asks the server
 * only for songs it hasn't already got a fresh link for.
 */
export async function fetchCastLinks(songs: CastLinkSong[], quality: StreamQuality): Promise<CastLinkItem[]> {
  const now = Date.now()
  const missing = songs.filter((song) => {
    const cached = cache.get(cacheKey(song.songId, quality))
    return cached === undefined || cached.expiresAt - REUSE_MARGIN_MS < now
  })

  if (missing.length > 0) {
    const request: GetCastLinksRequest = { songs: missing.map((song) => ({ songId: song.songId, coverArtId: song.coverArtId })), quality }
    const response = await authApiClient.post<GetCastLinksDto>('/api/Player/GetCastLinks', request)
    throwIfFailed(response)
    const expiresAt = Date.parse(response.data.expiresAt)
    response.data.links.forEach((link) => cache.set(cacheKey(link.songId, quality), { link, expiresAt }))
  }

  return songs.map((song) => cache.get(cacheKey(song.songId, quality))!.link)
}
