import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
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
  }
}

/** Where playing it says it's from: the same as playing it from its page */
export const downloadedSource = (collection: DownloadedCollection): PlaySource => collection.kind === 'liked'
  ? { kind: 'liked', id: null, name: 'Liked songs' }
  : { kind: collection.kind, id: collection.id, name: downloadedName(collection) }

export const isSameDownload = (collection: DownloadedCollection, kind: DownloadKind, id: string) =>
  collection.kind === kind && collection.id === id

/** Building a download from the page's data; `addedAt` is kept when it's already downloaded */

export const albumDownload = (album: GetAlbumDto, addedAt: number): DownloadedCollection => ({ kind: 'album', id: album.id, addedAt, album })

export const playlistDownload = (playlist: GetPlaylistDto, addedAt: number): DownloadedCollection =>
  ({ kind: 'playlist', id: playlist.id, addedAt, playlist })

export const likedDownload = (liked: GetLikedSongsDto, addedAt: number): DownloadedCollection =>
  ({ kind: 'liked', id: LIKED_DOWNLOAD_ID, addedAt, liked })
