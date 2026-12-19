/**
 * Centralised query keys for @tanstack/react-query.
 * Every useQuery / useMutation in the app should reference these keys rather than raw string literals.
 */
export enum QueryKeys {
  // ── Auth ──
  CurrentUser = 'currentUser',

  // ── Home ──
  Home = 'home',

  // ── Library ──
  Albums = 'albums',
  Album = 'album',
  Artists = 'artists',
  Artist = 'artist',
  LikedSongs = 'likedSongs',
  Genres = 'genres',
  Genre = 'genre',
  GenreAlbums = 'genreAlbums',
  GenreSongs = 'genreSongs',
  Years = 'years',
  YearAlbums = 'yearAlbums',
  YearSongs = 'yearSongs',
  Search = 'search',

  // ── Playlists ──
  Playlists = 'playlists',
  Playlist = 'playlist',
  PlaylistSuggestions = 'playlistSuggestions',

  // ── Player ──
  PlayQueue = 'playQueue',

  // ── Lyrics ──
  Lyrics = 'lyrics',

  // ── Radio ──
  Radio = 'radio',

  // ── Stations ──
  Station = 'station',

  // ── Discover ──
  Discover = 'discover',
  MadeForYouPlaylist = 'madeForYouPlaylist',
  DiscoverFeatures = 'discoverFeatures',
  ArtistGraph = 'artistGraph',
  TopTracks = 'topTracks',

  // ── Requests ──
  Requests = 'requests',
  RequestSearch = 'requestSearch',
  RequestSongAlbum = 'requestSongAlbum',
  RequestArtist = 'requestArtist',
  Releases = 'releases',
  SoulseekStatus = 'soulseekStatus',
  YouTubeDownloads = 'youTubeDownloads',

  // ── Wrap-up ──
  WrapUpYears = 'wrapUpYears',
  WrapUp = 'wrapUp',

  // ── Podcasts ──
  Podcasts = 'podcasts',
  Podcast = 'podcast',
  PodcastSearch = 'podcastSearch',

  // ── Audiobooks ──
  Audiobooks = 'audiobooks',
  Audiobook = 'audiobook',

  // ── Settings ──
  AccountSettings = 'accountSettings',

  // ── Discord ──
  DiscordSettings = 'discordSettings',
  PresenceCover = 'presenceCover',

  // ── Downloads ──
  /** Room left on the device; not from the API */
  DownloadFreeSpace = 'downloadFreeSpace',
  // ── Feedback ──
  NotForMe = 'notForMe',
}
