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

export const albumMeta = (album: AlbumSummaryItem): string =>
  album.year !== null ? `${album.artistName} · ${album.year}` : album.artistName

export const playlistMeta = (playlist: PlaylistSummaryItem): string =>
  `${pluralise(playlist.songCount, 'SONG')} · ${formatTotalDuration(playlist.durationSeconds)}`

export const artistMeta = (artist: ArtistSummaryItem): string => pluralise(artist.albumCount, 'ALBUM')

export const collectionMeta = (songCount: number, durationSeconds: number): string =>
  `${pluralise(songCount, 'SONG')} · ${formatTotalDuration(durationSeconds)}`
