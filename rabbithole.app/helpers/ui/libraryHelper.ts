import { formatTotalDuration } from '@/helpers/ui/formatHelper'
import { pluralise } from '@/helpers/ui/formatHelper'
import { AlbumSort } from '@/interfaces/api/enums/AlbumSort'
import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'
import { PlaylistSummaryItem } from '@/interfaces/api/shared/PlaylistSummaryItem'

export type LibraryView = 'playlists' | 'albums' | 'artists' | 'songs' | 'genres' | 'years' | 'downloads'

export const libraryViews: { view: LibraryView, label: string }[] = [
  { view: 'playlists', label: 'Playlists' },
  { view: 'albums', label: 'Albums' },
  { view: 'artists', label: 'Artists' },
  { view: 'songs', label: 'Songs' },
  { view: 'genres', label: 'Genres' },
  { view: 'years', label: 'Years' },
  // Kept on the device: what plays without a connection
  { view: 'downloads', label: 'Downloaded' },
]

export const isLibraryView = (value: unknown): value is LibraryView =>
  typeof value === 'string' && libraryViews.some((item) => item.view === value)

export const albumSortLabels: Record<AlbumSort, string> = {
  RecentlyAdded: 'RECENTLY ADDED',
  RecentlyPlayed: 'RECENTLY PLAYED',
  MostPlayed: 'MOST PLAYED',
  Alphabetical: 'A–Z',
}

const albumSortOrder: AlbumSort[] = ['RecentlyAdded', 'RecentlyPlayed', 'MostPlayed', 'Alphabetical']

export const nextAlbumSort = (sort: AlbumSort): AlbumSort =>
  albumSortOrder[(albumSortOrder.indexOf(sort) + 1) % albumSortOrder.length]

export type PlaylistSort = 'Name' | 'RecentlyAdded' | 'RecentlyPlayed' | 'MostSongs' | 'Longest'

export const playlistSortLabels: Record<PlaylistSort, string> = {
  Name: 'A–Z',
  RecentlyAdded: 'RECENTLY ADDED',
  RecentlyPlayed: 'RECENTLY PLAYED',
  MostSongs: 'MOST SONGS',
  Longest: 'LONGEST',
}

const playlistSortOrder: PlaylistSort[] = ['Name', 'RecentlyAdded', 'RecentlyPlayed', 'MostSongs', 'Longest']

export const isPlaylistSort = (value: unknown): value is PlaylistSort => playlistSortOrder.includes(value as PlaylistSort)

export const nextPlaylistSort = (sort: PlaylistSort): PlaylistSort =>
  playlistSortOrder[(playlistSortOrder.indexOf(sort) + 1) % playlistSortOrder.length]

const byName = (a: PlaylistSummaryItem, b: PlaylistSummaryItem) => a.name.localeCompare(b.name, undefined, { sensitivity: 'base', numeric: true })

/** Newest first; one without a date goes after those with one */
const byNewest = (a: string | null, b: string | null) => (b === null ? 0 : Date.parse(b)) - (a === null ? 0 : Date.parse(a))

/** A sorted copy. Ties, and playlists never played or with no date, fall back to A–Z */
export const sortPlaylists = (playlists: PlaylistSummaryItem[], sort: PlaylistSort): PlaylistSummaryItem[] => {
  const compare = (a: PlaylistSummaryItem, b: PlaylistSummaryItem): number => {
    switch (sort) {
      case 'Name':
        return 0
      case 'RecentlyAdded':
        return byNewest(a.createdAt, b.createdAt)
      case 'RecentlyPlayed':
        return byNewest(a.lastPlayedAt, b.lastPlayedAt)
      case 'MostSongs':
        return b.songCount - a.songCount
      case 'Longest':
        return b.durationSeconds - a.durationSeconds
    }
  }

  return [...playlists].sort((a, b) => compare(a, b) || byName(a, b))
}

export const albumMeta = (album: AlbumSummaryItem): string =>
  album.year !== null ? `${album.artistName} · ${album.year}` : album.artistName

export const playlistMeta = (playlist: PlaylistSummaryItem): string =>
  `${pluralise(playlist.songCount, 'SONG')} · ${formatTotalDuration(playlist.durationSeconds)}`

export const artistMeta = (artist: ArtistSummaryItem): string => pluralise(artist.albumCount, 'ALBUM')

export const collectionMeta = (songCount: number, durationSeconds: number): string =>
  `${pluralise(songCount, 'SONG')} · ${formatTotalDuration(durationSeconds)}`
