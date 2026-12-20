import { episodeToSong } from '@/helpers/ui/podcastHelper'
import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { DownloadedCollection, DownloadKind, LIKED_DOWNLOAD_ID } from '@/interfaces/downloads/DownloadedCollection'
import { PlaySource } from '@/interfaces/player/PlaySource'

/** Reading a downloaded collection the same way whatever it is */

export const downloadedSongs = (collection: DownloadedCollection): SongItem[] => {
  switch (collection.kind) {
    case 'album':
      return collection.album.songs
    case 'playlist':
      return collection.playlist.songs
    case 'liked':
      return collection.liked.songs
    case 'audiobook':
      return collection.audiobook.parts
    case 'episode':
      return [episodeToSong(collection.episode)]
  }
}

export const downloadedName = (collection: DownloadedCollection): string => {
  switch (collection.kind) {
    case 'album':
      return collection.album.name
    case 'playlist':
      return collection.playlist.name
    case 'liked':
      return 'Liked songs'
    case 'audiobook':
      return collection.audiobook.title
    case 'episode':
      return collection.episode.title
  }
}

export const downloadedSubtitle = (collection: DownloadedCollection): string => {
  switch (collection.kind) {
    case 'album':
      return collection.album.artistName
    case 'playlist':
      return `Playlist · ${collection.playlist.ownerName}`
    case 'liked':
      return 'Your liked songs'
    case 'audiobook':
      return `Audiobook · ${collection.audiobook.author ?? 'Unknown author'}`
    case 'episode':
      return `Episode · ${collection.episode.podcastTitle}`
  }
}

export const downloadedCoverArtId = (collection: DownloadedCollection): string | null => {
  switch (collection.kind) {
    case 'album':
      return collection.album.coverArtId
    case 'playlist':
      return collection.playlist.coverArtId
    case 'liked':
      return null
    case 'audiobook':
      return collection.audiobook.coverArtId
    case 'episode':
      return collection.episode.coverArtId
  }
}

/** Where playing it says it's from: the same as playing it from its page */
export const downloadedSource = (collection: DownloadedCollection): PlaySource => {
  switch (collection.kind) {
    case 'liked':
      return { kind: 'liked', id: null, name: 'Liked songs' }
    case 'audiobook':
      return { kind: 'audiobook', id: collection.id, name: collection.audiobook.title }
    case 'episode':
      return { kind: 'podcast', id: String(collection.episode.podcastId), name: collection.episode.podcastTitle }
    default:
      return { kind: collection.kind, id: collection.id, name: downloadedName(collection) }
  }
}

/** Where the download's page is, to open it from Library's downloads */
export const downloadedPage = (collection: DownloadedCollection) => {
  switch (collection.kind) {
    case 'album':
      return { pathname: '/album/[id]', params: { id: collection.id } } as const
    case 'playlist':
      return { pathname: '/playlist/[id]', params: { id: collection.id } } as const
    case 'liked':
      return { pathname: '/library', params: { view: 'songs' } } as const
    case 'audiobook':
      return { pathname: '/audiobook/[id]', params: { id: collection.id } } as const
    case 'episode':
      return { pathname: '/podcast/[id]', params: { id: String(collection.episode.podcastId) } } as const
  }
}

/** True for an audiobook or episode: spoken word, which keeps the listener's place */
export const isSpokenDownload = (collection: DownloadedCollection): boolean => collection.kind === 'audiobook' || collection.kind === 'episode'

export const isSameDownload = (collection: DownloadedCollection, kind: DownloadKind, id: string) =>
  collection.kind === kind && collection.id === id

/** Building a download from the page's data; `addedAt` is kept when it's already downloaded */

export const albumDownload = (album: GetAlbumDto, addedAt: number): DownloadedCollection => ({ kind: 'album', id: album.id, addedAt, album })

export const playlistDownload = (playlist: GetPlaylistDto, addedAt: number): DownloadedCollection =>
  ({ kind: 'playlist', id: playlist.id, addedAt, playlist })

export const likedDownload = (liked: GetLikedSongsDto, addedAt: number): DownloadedCollection =>
  ({ kind: 'liked', id: LIKED_DOWNLOAD_ID, addedAt, liked })

export const audiobookDownload = (audiobook: GetAudiobookDto, addedAt: number): DownloadedCollection =>
  ({ kind: 'audiobook', id: String(audiobook.id), addedAt, audiobook })

export const episodeDownload = (episode: PodcastEpisodeItem, addedAt: number): DownloadedCollection =>
  ({ kind: 'episode', id: episode.id, addedAt, episode })
