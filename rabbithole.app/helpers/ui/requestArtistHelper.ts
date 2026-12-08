import { StatusTone } from '@/helpers/ui/requestHelper'
import { GetRequestArtistDto, RequestArtistAlbumItem } from '@/interfaces/api/requests/GetRequestArtistDto'

export interface AlbumGroup {
  type: string
  title: string
  albums: RequestArtistAlbumItem[]
}

/** Lidarr's order on an artist's page */
const typeOrder = ['Album', 'EP', 'Single', 'Broadcast', 'Other']

const groupTitles: Record<string, string> = {
  Album: 'Albums',
  EP: 'EPs',
  Single: 'Singles',
  Broadcast: 'Broadcasts',
  Other: 'Other',
}

/** Albums, EPs, Singles, ... as on Lidarr's artist page; the albums keep their order (newest first) */
export const groupAlbumsByType = (albums: RequestArtistAlbumItem[]): AlbumGroup[] => {
  const types = [...new Set(albums.map((album) => album.albumType))]
    .sort((a, b) => rank(a) - rank(b))

  return types.map((type) => ({
    type,
    title: groupTitles[type] ?? type,
    albums: albums.filter((album) => album.albumType === type),
  }))
}

const rank = (type: string): number => {
  const index = typeOrder.indexOf(type)
  return index === -1 ? typeOrder.length : index
}

/** "2/5": how many of the group Lidarr has every track of */
export const groupCountLabel = (albums: RequestArtistAlbumItem[]): string =>
  `${albums.filter((album) => album.state === 'Complete').length}/${albums.length}`

/** Tracks on disk out of the album's tracks, or the download's progress */
export const albumStateLabel = (album: RequestArtistAlbumItem): string => {
  if (album.state === 'Downloading') {
    return album.progress !== null ? `DOWNLOADING ${Math.round(album.progress * 100)}%` : 'DOWNLOADING'
  }

  return `${album.trackFileCount}/${album.trackCount > 0 ? album.trackCount : '?'}`
}

/** Green when it's all there, amber on the way or part there, red when Lidarr is after it and has none */
export const albumStateTone = (album: RequestArtistAlbumItem): StatusTone => {
  switch (album.state) {
    case 'Complete':
      return 'positive'
    case 'Downloading':
    case 'Partial':
      return 'warning'
    default:
      return album.monitored ? 'negative' : 'neutral'
  }
}

/** "2024 · Live" */
export const albumMeta = (album: RequestArtistAlbumItem): string =>
  [album.releaseDate !== null ? new Date(album.releaseDate).getFullYear() : null, ...album.secondaryTypes]
    .filter((part) => part !== null)
    .join(' · ')

/** Missing or partly there, and nobody has asked for it yet */
export const canRequestAlbum = (album: RequestArtistAlbumItem): boolean =>
  album.state !== 'Complete' && album.state !== 'Downloading' && album.requestId === null && !album.requestedBySomeoneElse

/** "GROUP · ENDED · INDIE · ROCK" */
export const requestArtistMeta = (artist: GetRequestArtistDto): string =>
  [artist.artistType, artist.status === 'ended' ? 'Ended' : null, ...artist.genres.slice(0, 3)]
    .filter((part) => part !== null && part !== '')
    .join(' · ')
    .toUpperCase()

/**
 * What "Download everything" can do. It only fetches monitored albums: unmonitored ones (often singles that repeat an
 * album's tracks) are left alone unless someone requests them one by one
 *  - none: nothing is missing, so there's no button
 *  - unmonitored: everything missing is unmonitored, so the button is disabled
 */
export const downloadEverythingState = (artist: GetRequestArtistDto): 'none' | 'unmonitored' | 'available' => {
  const missing = artist.albums.filter((album) => album.state !== 'Complete')

  if (missing.length === 0) {
    return 'none'
  }

  return missing.some((album) => album.monitored) ? 'available' : 'unmonitored'
}
