import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'
import { AlbumSort } from '@/interfaces/api/enums/AlbumSort'
import { GetHomeDto } from '@/interfaces/api/home/GetHomeDto'
import { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import { GetAlbumsDto } from '@/interfaces/api/library/GetAlbumsDto'
import { GetArtistDto } from '@/interfaces/api/library/GetArtistDto'
import { GetArtistsDto } from '@/interfaces/api/library/GetArtistsDto'
import { GetLikedSongsDto } from '@/interfaces/api/library/GetLikedSongsDto'
import { SearchLibraryDto } from '@/interfaces/api/library/SearchLibraryDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { GetPlaylistsDto } from '@/interfaces/api/playlists/GetPlaylistsDto'
import { GetRadioDto } from '@/interfaces/api/radio/GetRadioDto'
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
