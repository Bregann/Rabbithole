import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'

export type DownloadKind = 'album' | 'playlist' | 'liked'

/** The id liked songs are downloaded under: there's only one list of them */
export const LIKED_DOWNLOAD_ID = 'liked'

interface DownloadedBase {
  id: string
  /** When it was first downloaded (ms since 1970), to list the newest first */
  addedAt: number
}

/**
 * An album, playlist or the liked songs, kept on the device. The page's own data is kept with it, so the page opens
 * without a connection and shows what was downloaded
 */
export type DownloadedCollection =
  | DownloadedBase & { kind: 'album', album: GetAlbumDto }
  | DownloadedBase & { kind: 'playlist', playlist: GetPlaylistDto }
  | DownloadedBase & { kind: 'liked', liked: GetLikedSongsDto }
