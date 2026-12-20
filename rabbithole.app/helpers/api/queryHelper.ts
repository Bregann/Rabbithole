import { QueryKeys } from '@/helpers/api/QueryKeys'
import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'
import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetAudiobooksDto } from '@/interfaces/api/audiobooks/GetAudiobooksDto'
import { GetArtistGraphDto } from '@/interfaces/api/discover/GetArtistGraphDto'
import { GetArtistTopTracksDto } from '@/interfaces/api/discover/GetArtistTopTracksDto'
import { GetDiscordSettingsDto } from '@/interfaces/api/discord/GetDiscordSettingsDto'
import { GetPresenceCoverDto } from '@/interfaces/api/discord/GetPresenceCoverDto'
import {
  downloadedAlbum,
  downloadedAudiobook,
  downloadedAudiobooks,
  downloadedLikedSongs,
  downloadedPlaylist,
  downloadedPodcast,
  downloadedPodcasts,
  fetchOrDownloaded,
} from '@/downloads/downloadedPages'
import {
  withPendingAudiobookProgress, withPendingPodcastProgress, withPendingPodcastsProgress,
} from '@/downloads/pendingProgress'
import { spokenProgressQueue } from '@/downloads/spokenProgressQueue'
import { GetDiscoverDto } from '@/interfaces/api/discover/GetDiscoverDto'
import { GetDiscoverFeaturesDto } from '@/interfaces/api/discover/GetDiscoverFeaturesDto'
import { GetMadeForYouPlaylistDto } from '@/interfaces/api/discover/GetMadeForYouPlaylistDto'
import { GetBlockedDto } from '@/interfaces/api/feedback/GetBlockedDto'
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
import { GetPodcastDto } from '@/interfaces/api/podcasts/GetPodcastDto'
import { GetPodcastsDto } from '@/interfaces/api/podcasts/GetPodcastsDto'
import { SearchPodcastsDto } from '@/interfaces/api/podcasts/SearchPodcastsDto'
import { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import { GetPlaylistSuggestionsDto } from '@/interfaces/api/playlists/GetPlaylistSuggestionsDto'
import { GetPlaylistsDto } from '@/interfaces/api/playlists/GetPlaylistsDto'
import { GetRadioDto } from '@/interfaces/api/radio/GetRadioDto'
import { GetReleasesDto } from '@/interfaces/api/requests/GetReleasesDto'
import { GetRequestArtistDto } from '@/interfaces/api/requests/GetRequestArtistDto'
import { GetRequestsDto } from '@/interfaces/api/requests/GetRequestsDto'
import { GetYouTubeDownloadsDto } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { GetSoulseekStatusDto } from '@/interfaces/api/requests/GetSoulseekStatusDto'
import { SearchRequestablesDto } from '@/interfaces/api/requests/SearchRequestablesDto'
import { SearchSongAlbumDto } from '@/interfaces/api/requests/SearchSongAlbumDto'
import { GetAccountSettingsDto } from '@/interfaces/api/settings/GetAccountSettingsDto'
import { GetStationDto } from '@/interfaces/api/stations/GetStationDto'
import { GetStationRequest } from '@/interfaces/api/stations/GetStationRequest'
import { GetWrapUpDto } from '@/interfaces/api/wrapUp/GetWrapUpDto'
import { GetWrapUpYearsDto } from '@/interfaces/api/wrapUp/GetWrapUpYearsDto'
import { RadioSeed } from '@/interfaces/radio/RadioSeed'
import { SongToRequest } from '@/interfaces/requests/SongToRequest'
import { QueryClient, QueryExecuteOptions, QueryKey, infiniteQueryOptions, keepPreviousData, queryOptions } from '@tanstack/react-query'

/**
 * Every query the app makes is defined here (key, fetch and shared options), so a changed endpoint or a deprecated
 * option is fixed in this one file. Screens pass these to useQuery / useInfiniteQuery, adding only screen-specific
 * options such as `enabled`; code outside a screen loads them with fetchQueryData rather than calling the
 * QueryClient itself. Mutations have the same arrangement in helpers/mutations.
 */

/**
 * GET for a query: resolves with the body, or throws an ApiError so the query shows its error state. A timeout
 * replaces the usual one for the rare endpoint that waits on something slow.
 */
export const getData = async <T>(url: string, params?: Record<string, string | number>, timeout?: number): Promise<T> => {
  const response = await authApiClient.get<T>(url, { params, timeout })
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

// Downloaded albums, playlists and liked songs start from their saved copy (marked out of date, so the server's is fetched
// straight after): they open at once, and without a connection

export const albumQuery = (albumId: string) => queryOptions({
  queryKey: [QueryKeys.Album, albumId],
  queryFn: (context) => fetchOrDownloaded(() => getData<GetAlbumDto>('/api/Library/GetAlbum', { albumId }), () => downloadedAlbum(albumId), context),
  initialData: () => downloadedAlbum(albumId),
  initialDataUpdatedAt: 0,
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
  queryFn: (context) => fetchOrDownloaded(() => getData<GetLikedSongsDto>('/api/Library/GetLikedSongs'), downloadedLikedSongs, context),
  initialData: downloadedLikedSongs,
  initialDataUpdatedAt: 0,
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
  queryFn: (context) => fetchOrDownloaded(() => getData<GetPlaylistDto>('/api/Playlists/GetPlaylist', { playlistId }), () => downloadedPlaylist(playlistId), context),
  initialData: () => downloadedPlaylist(playlistId),
  initialDataUpdatedAt: 0,
})

/** Several similar-song lookups per call, so it isn't refetched on every visit; adding a song invalidates it */
export const playlistSuggestionsQuery = (playlistId: string) => queryOptions({
  queryKey: [QueryKeys.PlaylistSuggestions, playlistId],
  queryFn: () => getData<GetPlaylistSuggestionsDto>('/api/Playlists/GetPlaylistSuggestions', { playlistId }),
  staleTime: 10 * 60 * 1000,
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

// ── Stations ──

/** Each batch is new: the songs are random and the host's clips are planned on the server, so it's never reused */
export const stationQuery = (request: GetStationRequest) => queryOptions({
  queryKey: [QueryKeys.Station, request.kind, request.id, request.opening],
  queryFn: () => getData<GetStationDto>('/api/Stations/GetStation', {
    kind: request.kind,
    opening: String(request.opening),
    ...(request.id !== null ? { id: request.id } : {}),
    ...(request.timeZone !== null ? { timeZone: request.timeZone } : {}),
  }),
  staleTime: 0,
  gcTime: 0,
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

// ── Wrap-up ──

/** Years are counted in the listener's own time zone, so the query is per time zone */
export const wrapUpYearsQuery = (timeZone: string) => queryOptions({
  queryKey: [QueryKeys.WrapUpYears, timeZone],
  queryFn: () => getData<GetWrapUpYearsDto>('/api/WrapUp/GetWrapUpYears', { timeZone }),
  staleTime: 10 * 60 * 1000,
})

/** Matching the top songs, albums and artists to the library takes a moment, and a year only changes slowly */
export const wrapUpQuery = (year: number, timeZone: string) => queryOptions({
  queryKey: [QueryKeys.WrapUp, year, timeZone],
  queryFn: () => getData<GetWrapUpDto>('/api/WrapUp/GetWrapUp', { year, timeZone }),
  staleTime: 10 * 60 * 1000,
})

/** What the server has beyond Navidrome: the graph (Deezer), requests (Lidarr) and Soulseek status (slskd) */
export const discoverFeaturesQuery = () => queryOptions({
  queryKey: [QueryKeys.DiscoverFeatures],
  queryFn: () => getData<GetDiscoverFeaturesDto>('/api/Discover/GetFeatures'),
  staleTime: 10 * 60 * 1000,
})

/** From an artist's name or Deezer id; the API keeps each graph for hours, so this does too for a while */
export const artistGraphQuery = (start: { artistName?: string, deezerArtistId?: number }) => queryOptions({
  queryKey: [QueryKeys.ArtistGraph, start.deezerArtistId ?? null, start.artistName ?? null],
  queryFn: () => getData<GetArtistGraphDto>('/api/Graph/GetArtistGraph', {
    ...(start.deezerArtistId !== undefined ? { deezerArtistId: start.deezerArtistId } : {}),
    ...(start.artistName !== undefined ? { artistName: start.artistName } : {}),
  }),
  staleTime: 30 * 60 * 1000,
})

export const topTracksQuery = (deezerArtistId: number) => queryOptions({
  queryKey: [QueryKeys.TopTracks, deezerArtistId],
  queryFn: () => getData<GetArtistTopTracksDto>('/api/Graph/GetTopTracks', { deezerArtistId }),
  staleTime: 30 * 60 * 1000,
})

// ── Requests ──

/** Statuses move while Lidarr downloads, so the list refreshes itself while it's on screen */
export const requestsQuery = () => queryOptions({
  queryKey: [QueryKeys.Requests],
  queryFn: () => getData<GetRequestsDto>('/api/Requests/GetRequests'),
  refetchInterval: 5000,
})

/** Checks often while something is downloading, so the progress bars move */
export const youTubeDownloadsQuery = () => queryOptions({
  queryKey: [QueryKeys.YouTubeDownloads],
  queryFn: () => getData<GetYouTubeDownloadsDto>('/api/Requests/GetYouTubeDownloads'),
  refetchInterval: (query) =>
    query.state.data?.downloads.some((download) => download.status === 'Queued' || download.status === 'Downloading') ? 2000 : 30000,
})

export const requestSearchQuery = (query: string) => queryOptions({
  queryKey: [QueryKeys.RequestSearch, query],
  queryFn: () => getData<SearchRequestablesDto>('/api/Requests/Search', { query }),
  placeholderData: keepPreviousData,
})

export const requestSongAlbumQuery = (song: SongToRequest) => queryOptions({
  queryKey: [QueryKeys.RequestSongAlbum, song.artistName, song.title, song.albumName],
  queryFn: () => getData<SearchSongAlbumDto>('/api/Requests/SearchSongAlbum', {
    artistName: song.artistName,
    songTitle: song.title,
    ...(song.albumName !== null ? { albumTitle: song.albumName } : {}),
  }),
})

// Lidarr waits for every indexer before it answers, which can take well over a minute
const RELEASE_SEARCH_TIMEOUT_MS = 150_000

/** Lidarr keeps a search's results for 30 minutes, after which grabbing one fails; refreshed well before that */
/**
 * An artist's discography as Lidarr has it. Opening one Lidarr doesn't have adds them, and their albums arrive a few
 * seconds later, so it asks again quickly until they do, and while anything is downloading
 */
export const requestArtistQuery = (foreignArtistId: string) => queryOptions({
  queryKey: [QueryKeys.RequestArtist, foreignArtistId],
  queryFn: () => getData<GetRequestArtistDto>('/api/RequestArtists/GetArtist', { foreignArtistId }),
  refetchInterval: (query) => {
    const data = query.state.data

    if (data?.refreshing === true) {
      return 3000
    }

    return data?.albums.some((album) => album.state === 'Downloading') === true ? 5000 : false
  },
})

export const releasesQuery = (requestId: number) => queryOptions({
  queryKey: [QueryKeys.Releases, requestId],
  queryFn: () => getData<GetReleasesDto>('/api/Requests/GetReleases', { requestId }, RELEASE_SEARCH_TIMEOUT_MS),
  staleTime: 10 * 60 * 1000,
  retry: false,
})

/** slskd drops its connection now and then, so the status is checked every few seconds while it's on screen */
export const soulseekStatusQuery = () => queryOptions({
  queryKey: [QueryKeys.SoulseekStatus],
  queryFn: () => getData<GetSoulseekStatusDto>('/api/Soulseek/GetStatus'),
  refetchInterval: 4000,
})

// ── Podcasts ──
// Without a connection these list the downloaded episodes. Places listened to offline and not yet sent are shown
// over the server's (downloads/pendingProgress) as the data is read, not as it's fetched: offline, a page already in
// the cache keeps its data when the refetch fails, and the cache itself (and the downloads synced from it) keeps the
// server's places

export const podcastsQuery = () => queryOptions({
  queryKey: [QueryKeys.Podcasts],
  queryFn: (context) => fetchOrDownloaded(() => getData<GetPodcastsDto>('/api/Podcasts/GetPodcasts'), downloadedPodcasts, context),
  select: (data) => withPendingPodcastsProgress(data, spokenProgressQueue.pending()),
})

export const podcastQuery = (podcastId: number) => queryOptions({
  queryKey: [QueryKeys.Podcast, podcastId],
  queryFn: (context) => fetchOrDownloaded(() => getData<GetPodcastDto>('/api/Podcasts/GetPodcast', { podcastId }), () => downloadedPodcast(podcastId), context),
  select: (data) => withPendingPodcastProgress(data, spokenProgressQueue.pending()),
})

/** The directory's results barely change, so the same search isn't sent again for a while */
export const podcastSearchQuery = (query: string) => queryOptions({
  queryKey: [QueryKeys.PodcastSearch, query],
  queryFn: () => getData<SearchPodcastsDto>('/api/Podcasts/SearchPodcasts', { query }),
  placeholderData: keepPreviousData,
  staleTime: 10 * 60 * 1000,
})

// ── Audiobooks ──

// A downloaded book opens from its saved copy, like an album; without a connection the list is the downloaded books

export const audiobooksQuery = () => queryOptions({
  queryKey: [QueryKeys.Audiobooks],
  queryFn: (context) => fetchOrDownloaded(() => getData<GetAudiobooksDto>('/api/Audiobooks/GetAudiobooks'), downloadedAudiobooks, context),
})

// Places listened to offline are shown over the server's as the data is read, as on the podcast pages
export const audiobookQuery = (audiobookId: number) => queryOptions({
  queryKey: [QueryKeys.Audiobook, audiobookId],
  queryFn: (context) => fetchOrDownloaded(() => getData<GetAudiobookDto>('/api/Audiobooks/GetAudiobook', { audiobookId }), () => downloadedAudiobook(audiobookId), context),
  initialData: () => downloadedAudiobook(audiobookId),
  initialDataUpdatedAt: 0,
  select: (data) => withPendingAudiobookProgress(data, spokenProgressQueue.pending()),
})

// ── Settings ──

export const accountSettingsQuery = () => queryOptions({
  queryKey: [QueryKeys.AccountSettings],
  queryFn: () => getData<GetAccountSettingsDto>('/api/Settings/GetAccountSettings'),
})

export const notForMeQuery = () => queryOptions({
  queryKey: [QueryKeys.NotForMe],
  queryFn: () => getData<GetBlockedDto>('/api/Feedback/GetBlocked'),
})

// ── Discord ──

/** Whether the server has a Discord application set up; it changes only when the server's settings do */
export const discordSettingsQuery = () => queryOptions({
  queryKey: [QueryKeys.DiscordSettings],
  queryFn: () => getData<GetDiscordSettingsDto>('/api/Discord/GetDiscordSettings'),
  staleTime: Infinity,
})

/** The link lasts a day from when it was last asked for, so asking again twice a day keeps it working */
export const presenceCoverQuery = (coverArtId: string) => queryOptions({
  queryKey: [QueryKeys.PresenceCover, coverArtId],
  queryFn: () => getData<GetPresenceCoverDto>('/api/Discord/GetPresenceCover', { coverArtId }),
  staleTime: 12 * 60 * 60 * 1000,
})
