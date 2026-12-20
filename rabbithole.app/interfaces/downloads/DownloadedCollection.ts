import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'

export type DownloadKind = 'album' | 'playlist' | 'liked' | 'audiobook' | 'episode'

/** The id liked songs are downloaded under: there's only one list of them */
export const LIKED_DOWNLOAD_ID = 'liked'

interface DownloadedBase {
  id: string
  /** When it was first downloaded (ms since 1970), to list the newest first */
  addedAt: number
}

/**
 * An album, playlist, the liked songs, an audiobook (all its parts) or a podcast episode, kept on the device. The
 * page's own data is kept with it, so the page opens without a connection and shows what was downloaded. An episode
 * keeps only itself: offline, its podcast's page lists the episodes downloaded from it
 */
export type DownloadedCollection =
  | DownloadedBase & { kind: 'album', album: GetAlbumDto }
  | DownloadedBase & { kind: 'playlist', playlist: GetPlaylistDto }
  | DownloadedBase & { kind: 'liked', liked: GetLikedSongsDto }
  | DownloadedBase & { kind: 'audiobook', audiobook: GetAudiobookDto }
  | DownloadedBase & { kind: 'episode', episode: PodcastEpisodeItem }
