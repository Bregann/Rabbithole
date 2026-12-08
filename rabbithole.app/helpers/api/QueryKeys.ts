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

  // ── Player ──
  PlayQueue = 'playQueue',

  // ── Lyrics ──
  Lyrics = 'lyrics',

  // ── Radio ──
  Radio = 'radio',

  // ── Discover ──
  Discover = 'discover',
  MadeForYouPlaylist = 'madeForYouPlaylist',

  // ── Settings ──
  AccountSettings = 'accountSettings',
}
