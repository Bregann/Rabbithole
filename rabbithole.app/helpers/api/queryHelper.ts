import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'
import { GetDiscoverDto } from '@/interfaces/api/discover/GetDiscoverDto'
import { GetMadeForYouPlaylistDto } from '@/interfaces/api/discover/GetMadeForYouPlaylistDto'
import { AlbumSort } from '@/interfaces/api/enums/AlbumSort'
import { GetHomeDto } from '@/interfaces/api/home/GetHomeDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetAlbumsDto } from '@/interfaces/api/library/GetAlbumsDto'
import { GetArtistDto } from '@/interfaces/api/library/GetArtistDto'
import { GetArtistsDto } from '@/interfaces/api/library/GetArtistsDto'
import { GetGenreDto } from '@/interfaces/api/library/GetGenreDto'
import { GetGenreSongsDto } from '@/interfaces/api/library/GetGenreSongsDto'
import { GetGenresDto } from '@/interfaces/api/library/GetGenresDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { GetYearSongsDto } from '@/interfaces/api/library/GetYearSongsDto'
import { GetYearsDto } from '@/interfaces/api/library/GetYearsDto'
import { SearchLibraryDto } from '@/interfaces/api/library/SearchLibraryDto'
import { GetLyricsDto } from '@/interfaces/api/lyrics/GetLyricsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { GetPlaylistsDto } from '@/interfaces/api/playlists/GetPlaylistsDto'
import { GetRadioDto } from '@/interfaces/api/radio/GetRadioDto'
import { GetAccountSettingsDto } from '@/interfaces/api/settings/GetAccountSettingsDto'
import { RadioSeed } from '@/interfaces/radio/RadioSeed'
import { QueryClient, QueryExecuteOptions, QueryKey, infiniteQueryOptions, keepPreviousData, queryOptions } from '@tanstack/react-query'

/**
 * Every query the app makes is defined here (key, fetch and shared options), so a changed endpoint or a deprecated
 * option is fixed in this one file. Screens pass these to useQuery / useInfiniteQuery, adding only screen-specific
 * options such as `enabled`; code outside a screen loads them with fetchQueryData rather than calling the
 * QueryClient itself. Mutations have the same arrangement in helpers/mutations.
 */

/** GET for a query: resolves with the body, or throws an ApiError so the query shows its error state */
export const getData = async <T>(url: string, params?: Record<string, string | number>): Promise<T> => {
  const response = await authApiClient.get<T>(url, { params })
  throwIfFailed(response)
  return response.data
}

/**
 * Loads a query outside a screen (e.g. the right-click menus): cached data while it's fresh, otherwise a fetch.
 * Rejects with the fetch's error.
 */
export const fetchQueryData = <T, TKey extends QueryKey>(
  queryClient: QueryClient,
  options: QueryExecuteOptions<T, Error, T, T, TKey>,
): Promise<T> => queryClient.query(options)

// ── Home ──

export const homeQuery = () => queryOptions({
  queryKey: [QueryKeys.Home],
  queryFn: () => getData<GetHomeDto>('/api/Home/GetHome'),
})

// ── Library ──

export const ALBUM_PAGE_SIZE = 60

export const albumsQuery = (sort: AlbumSort) => infiniteQueryOptions({
  queryKey: [QueryKeys.Albums, sort],
  queryFn: ({ pageParam }) => getData<GetAlbumsDto>('/api/Library/GetAlbums', { sort, offset: pageParam, size: ALBUM_PAGE_SIZE }),
  initialPageParam: 0,
  getNextPageParam: (lastPage, pages) => (lastPage.hasMore ? pages.length * ALBUM_PAGE_SIZE : undefined),
})

export const albumQuery = (albumId: string) => queryOptions({
  queryKey: [QueryKeys.Album, albumId],
  queryFn: () => getData<GetAlbumDto>('/api/Library/GetAlbum', { albumId }),
})

export const artistsQuery = () => queryOptions({
  queryKey: [QueryKeys.Artists],
  queryFn: () => getData<GetArtistsDto>('/api/Library/GetArtists'),
})

export const artistQuery = (artistId: string) => queryOptions({
  queryKey: [QueryKeys.Artist, artistId],
  queryFn: () => getData<GetArtistDto>('/api/Library/GetArtist', { artistId }),
})

export const likedSongsQuery = () => queryOptions({
  queryKey: [QueryKeys.LikedSongs],
  queryFn: () => getData<GetLikedSongsDto>('/api/Library/GetLikedSongs'),
})

export const genresQuery = () => queryOptions({
  queryKey: [QueryKeys.Genres],
  queryFn: () => getData<GetGenresDto>('/api/Library/GetGenres'),
})

export const genreQuery = (genre: string) => queryOptions({
  queryKey: [QueryKeys.Genre, genre],
  queryFn: () => getData<GetGenreDto>('/api/Library/GetGenre', { genre }),
})

export const genreAlbumsQuery = (genre: string) => infiniteQueryOptions({
  queryKey: [QueryKeys.GenreAlbums, genre],
  queryFn: ({ pageParam }) => getData<GetAlbumsDto>('/api/Library/GetGenreAlbums', { genre, offset: pageParam, size: ALBUM_PAGE_SIZE }),
  initialPageParam: 0,
  getNextPageParam: (lastPage, pages) => (lastPage.hasMore ? pages.length * ALBUM_PAGE_SIZE : undefined),
})

export const SONG_PAGE_SIZE = 100

export const genreSongsQuery = (genre: string) => infiniteQueryOptions({
  queryKey: [QueryKeys.GenreSongs, genre],
  queryFn: ({ pageParam }) => getData<GetGenreSongsDto>('/api/Library/GetGenreSongs', { genre, offset: pageParam, size: SONG_PAGE_SIZE }),
  initialPageParam: 0,
  getNextPageParam: (lastPage, pages) => (lastPage.hasMore ? pages.length * SONG_PAGE_SIZE : undefined),
})

/** The server reads every album to count them by year, so the overview is kept a while */
export const yearsQuery = () => queryOptions({
  queryKey: [QueryKeys.Years],
  queryFn: () => getData<GetYearsDto>('/api/Library/GetYears'),
  staleTime: 10 * 60 * 1000,
})

export const yearAlbumsQuery = (fromYear: number, toYear: number) => infiniteQueryOptions({
  queryKey: [QueryKeys.YearAlbums, fromYear, toYear],
  queryFn: ({ pageParam }) => getData<GetAlbumsDto>('/api/Library/GetYearAlbums', { fromYear, toYear, offset: pageParam, size: ALBUM_PAGE_SIZE }),
  initialPageParam: 0,
  getNextPageParam: (lastPage, pages) => (lastPage.hasMore ? pages.length * ALBUM_PAGE_SIZE : undefined),
})

/** A big range comes back as a random selection, so it's kept a while rather than reshuffled on every visit */
export const yearSongsQuery = (fromYear: number, toYear: number) => queryOptions({
  queryKey: [QueryKeys.YearSongs, fromYear, toYear],
  queryFn: () => getData<GetYearSongsDto>('/api/Library/GetYearSongs', { fromYear, toYear }),
  staleTime: 10 * 60 * 1000,
})

/** Keeps the last results on screen while the next search loads */
export const searchQuery = (query: string) => queryOptions({
  queryKey: [QueryKeys.Search, query],
  queryFn: () => getData<SearchLibraryDto>('/api/Library/Search', { query }),
  placeholderData: keepPreviousData,
})

// ── Playlists ──

export const playlistsQuery = () => queryOptions({
  queryKey: [QueryKeys.Playlists],
  queryFn: () => getData<GetPlaylistsDto>('/api/Playlists/GetPlaylists'),
})

export const playlistQuery = (playlistId: string) => queryOptions({
  queryKey: [QueryKeys.Playlist, playlistId],
  queryFn: () => getData<GetPlaylistDto>('/api/Playlists/GetPlaylist', { playlistId }),
})

// ── Lyrics ──

/** A song's lyrics don't change, so they're fetched once per song */
export const lyricsQuery = (songId: string) => queryOptions({
  queryKey: [QueryKeys.Lyrics, songId],
  queryFn: () => getData<GetLyricsDto>('/api/Lyrics/GetLyrics', { songId }),
  staleTime: Infinity,
})

// ── Radio ──

const radioEndpoints: Record<RadioSeed['kind'], { url: string, param: string }> = {
  song: { url: '/api/Radio/GetSongRadio', param: 'songId' },
  album: { url: '/api/Radio/GetAlbumRadio', param: 'albumId' },
  artist: { url: '/api/Radio/GetArtistRadio', param: 'artistId' },
}

/** Kept a few minutes, so starting the same radio again straight away plays the same songs */
export const radioQuery = (seed: RadioSeed) => queryOptions({
  queryKey: [QueryKeys.Radio, seed.kind, seed.id],
  queryFn: () => getData<GetRadioDto>(radioEndpoints[seed.kind].url, { [radioEndpoints[seed.kind].param]: seed.id }),
  staleTime: 5 * 60 * 1000,
})

// ── Discover ──

export const discoverQuery = () => queryOptions({
  queryKey: [QueryKeys.Discover],
  queryFn: () => getData<GetDiscoverDto>('/api/Discover/GetDiscover'),
})

/** Matching ~50 songs to the library takes a moment, and ListenBrainz only changes the playlists weekly or daily */
export const madeForYouPlaylistQuery = (playlistId: string) => queryOptions({
  queryKey: [QueryKeys.MadeForYouPlaylist, playlistId],
  queryFn: () => getData<GetMadeForYouPlaylistDto>('/api/Discover/GetMadeForYouPlaylist', { playlistId }),
  staleTime: 10 * 60 * 1000,
})

// ── Settings ──

export const accountSettingsQuery = () => queryOptions({
  queryKey: [QueryKeys.AccountSettings],
  queryFn: () => getData<GetAccountSettingsDto>('/api/Settings/GetAccountSettings'),
})
