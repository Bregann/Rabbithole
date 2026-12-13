import { RequestableAlbumState } from '@/interfaces/api/enums/RequestableAlbumState'

/** An artist as Lidarr has them: their details and every album, with what's on disk */
export interface GetRequestArtistDto {
  foreignArtistId: string
  name: string
  disambiguation: string | null
  /** Person, Group, ... */
  artistType: string | null
  /** continuing or ended */
  status: string | null
  overview: string | null
  genres: string[]
  imageUrl: string | null
  /** A wide picture for the top of the page */
  fanartUrl: string | null
  /** Lidarr monitors the artist. Artists opened in requests start unmonitored */
  monitored: boolean
  /** Lidarr monitors the artist and grabs their new releases */
  monitoringNewReleases: boolean
  libraryArtistId: string | null
  /** The artist's page in Lidarr's web app; admins only */
  lidarrUrl: string | null
  /** The signed-in user's request for everything by them */
  requestId: number | null
  /** Lidarr has only just added the artist and is still fetching their albums */
  refreshing: boolean
  /** Newest first */
  albums: RequestArtistAlbumItem[]
}

export interface RequestArtistAlbumItem {
  foreignAlbumId: string
  title: string
  /** Album, EP, Single, Broadcast or Other */
  albumType: string
  /** Live, Compilation, Remix, ... */
  secondaryTypes: string[]
  releaseDate: string | null
  coverUrl: string | null
  trackFileCount: number
  /** 0 when Lidarr doesn't know */
  trackCount: number
  state: RequestableAlbumState
  /** 0 to 1 while downloading */
  progress: number | null
  /** Lidarr is looking for it */
  monitored: boolean
  libraryAlbumId: string | null
  /** The signed-in user's request for it, which opens the release search */
  requestId: number | null
  requestedBySomeoneElse: boolean
}
