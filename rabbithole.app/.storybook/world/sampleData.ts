import { coverArtUrl } from '@/helpers/api/mediaUrls'
import type { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import type { GetArtistGraphDto, GraphArtistItem } from '@/interfaces/api/discover/GetArtistGraphDto'
import type { TopTrackItem } from '@/interfaces/api/discover/GetArtistTopTracksDto'
import type { LyricsLineItem } from '@/interfaces/api/lyrics/GetLyricsDto'
import type { GetAlbumDto } from '@/interfaces/api/library/GetAlbumDto'
import type { GetPlaylistDto } from '@/interfaces/api/playlists/GetPlaylistDto'
import type { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import type { GetRequestArtistDto, RequestArtistAlbumItem } from '@/interfaces/api/requests/GetRequestArtistDto'
import type { RequestableAlbumItem, RequestableArtistItem } from '@/interfaces/api/requests/SearchRequestablesDto'
import type { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import type { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'
import type { PlaylistSummaryItem } from '@/interfaces/api/shared/PlaylistSummaryItem'
import type { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import type { SongItem } from '@/interfaces/api/shared/SongItem'
import type { CastDevice } from '@/interfaces/cast/CastDevice'
import type { RemoteDevice } from '@/interfaces/remote/RemoteDevice'

/** Sample library for stories, from the mock library's made-up artists. Covers are drawn from the ids (mocks/mediaUrls) */
export const song = (overrides: Partial<SongItem> = {}): SongItem => ({
  id: 'so-1',
  title: 'Harbour Lights',
  artistName: 'The Lowlands',
  artistId: 'ar-1',
  albumName: 'Paper Moons',
  albumId: 'al-1',
  podcastId: null,
  audiobookId: null,
  coverArtId: 'al-1',
  contentType: 'audio/flac',
  durationSeconds: 222,
  trackNumber: 1,
  isFavourite: false,
  playCount: 86,
  kind: 'Song',
  ...overrides,
})

const paperMoons = ['Harbour Lights', 'Paper Cranes', 'Driftwood', 'Quiet Engine', 'Morning Static', 'Lanterns', 'Low Tide', 'Coastline']

/** Paper Moons, in order */
export const albumSongs: SongItem[] = paperMoons.map((title, i) => song({
  id: `so-${i + 1}`,
  title,
  trackNumber: i + 1,
  durationSeconds: 170 + ((i * 47) % 110),
  isFavourite: i === 0 || i === 5,
  playCount: Math.max(0, 86 - i * 11),
}))

export const episode = (overrides: Partial<SongItem> = {}): SongItem => song({
  id: 'episode-12',
  title: 'The bakery at 3am',
  artistName: 'Night Shift',
  artistId: null,
  albumName: 'Night Shift',
  albumId: null,
  podcastId: 4,
  coverArtId: 'podcast-4',
  contentType: 'audio/mpeg',
  durationSeconds: 2_520,
  trackNumber: null,
  playCount: 0,
  kind: 'Episode',
  ...overrides,
})

export const audiobookPart = (overrides: Partial<SongItem> = {}): SongItem => song({
  id: 'bookpart-3',
  title: 'A Storm from the West',
  artistName: 'Ada Wren',
  artistId: null,
  albumName: 'The Lantern Keeper',
  albumId: null,
  audiobookId: 1,
  coverArtId: 'audiobook-1',
  contentType: 'audio/mp4',
  durationSeconds: 1_840,
  trackNumber: 3,
  playCount: 0,
  kind: 'AudiobookPart',
  ...overrides,
})

/** A whole book as its page has it: three parts, resumed half way through the second */
export const audiobookDetail = (overrides: Partial<GetAudiobookDto> = {}): GetAudiobookDto => ({
  id: 1,
  title: 'The Lantern Keeper',
  author: 'Ada Wren',
  narrator: 'Juno Grey',
  description: 'A keeper, a storm and a light that must not go out.',
  year: 2024,
  coverArtId: 'audiobook-1',
  durationSeconds: 5_520,
  listenedSeconds: 2_760,
  isFinished: false,
  resumePartId: 'bookpart-2',
  resumePositionSeconds: 920,
  parts: [
    audiobookPart({ id: 'bookpart-1', title: 'Part 1', trackNumber: 1 }),
    audiobookPart({ id: 'bookpart-2', title: 'Part 2', trackNumber: 2 }),
    audiobookPart({ id: 'bookpart-3', title: 'Part 3', trackNumber: 3 }),
  ],
  chapters: [],
  ...overrides,
})

/** A station host's break, as a station's queue holds it */
export const hostClip = (overrides: Partial<SongItem> = {}): SongItem => song({
  id: 'hostclip-12',
  title: 'Coming up: Paper Cranes',
  artistName: 'Rabbit',
  artistId: null,
  albumName: 'Rabbithole Radio',
  albumId: null,
  coverArtId: null,
  contentType: 'audio/mpeg',
  durationSeconds: 9,
  trackNumber: null,
  playCount: 0,
  kind: 'HostClip',
  ...overrides,
})

export const podcastEpisode = (overrides: Partial<PodcastEpisodeItem> = {}): PodcastEpisodeItem => ({
  id: '12',
  podcastId: 4,
  podcastTitle: 'Night Shift',
  title: 'The bakery at 3am',
  summary: 'Episode 4 of Night Shift. Conversations with the people who keep things running while everyone sleeps.',
  publishedAt: '2026-12-12T06:00:00Z',
  durationSeconds: 2_520,
  coverArtId: 'podcast-4',
  contentType: 'audio/mpeg',
  seasonNumber: 1,
  episodeNumber: 4,
  positionSeconds: 0,
  isPlayed: false,
  ...overrides,
})

export const album = (overrides: Partial<AlbumSummaryItem> = {}): AlbumSummaryItem => ({
  id: 'al-1',
  name: 'Paper Moons',
  artistName: 'The Lowlands',
  artistId: 'ar-1',
  coverArtId: 'al-1',
  year: 2024,
  songCount: 8,
  ...overrides,
})

export const albums: AlbumSummaryItem[] = [
  album(),
  album({ id: 'al-2', name: 'Saltwater Hymns', artistName: 'Marlow Pike', artistId: 'ar-2', coverArtId: 'al-2', year: 2023, songCount: 6 }),
  album({ id: 'al-3', name: 'Static Bloom', artistName: 'Neon Orchard', artistId: 'ar-3', coverArtId: 'al-3', year: 2025, songCount: 7 }),
  album({ id: 'al-4', name: 'Low Orbit', artistName: 'Kestrel & Vine', artistId: 'ar-4', coverArtId: 'al-4', year: 2022, songCount: 6 }),
  album({ id: 'al-5', name: 'After Hours Radio', artistName: 'Juno Grey', artistId: 'ar-5', coverArtId: 'al-5', year: 2024, songCount: 5 }),
  album({ id: 'al-6', name: 'Northbound', artistName: 'The Tall Pines', artistId: 'ar-6', coverArtId: 'al-6', year: 1998, songCount: 7 }),
]

export const artist = (overrides: Partial<ArtistSummaryItem> = {}): ArtistSummaryItem => ({
  id: 'ar-1',
  name: 'The Lowlands',
  coverArtId: 'ar-1',
  albumCount: 1,
  ...overrides,
})

export const artists: ArtistSummaryItem[] = [
  artist(),
  artist({ id: 'ar-2', name: 'Marlow Pike', coverArtId: 'ar-2' }),
  artist({ id: 'ar-3', name: 'Neon Orchard', coverArtId: 'ar-3' }),
  artist({ id: 'ar-7', name: 'Ada Wren', coverArtId: 'ar-7', albumCount: 2 }),
]

export const playlist = (overrides: Partial<PlaylistSummaryItem> = {}): PlaylistSummaryItem => ({
  id: 'pl-1',
  name: 'Late Night Drives',
  coverArtId: 'pl-1',
  songCount: 8,
  durationSeconds: 1_740,
  createdAt: '2026-03-01T12:00:00Z',
  lastPlayedAt: null,
  ...overrides,
})

export const playlists: PlaylistSummaryItem[] = [
  playlist(),
  playlist({ id: 'pl-2', name: 'Gym Rotation', coverArtId: 'pl-2', songCount: 7, durationSeconds: 1_500 }),
  playlist({ id: 'pl-3', name: 'Sunday Kitchen', coverArtId: 'pl-3', songCount: 6, durationSeconds: 1_440 }),
]

export const castDevices: CastDevice[] = [
  { id: 'chromecast-1', kind: 'chromecast', name: 'Living Room', model: 'Google Nest Mini', hasScreen: false },
  { id: 'chromecast-2', kind: 'chromecast', name: 'Bedroom TV', model: 'Chromecast with Google TV', hasScreen: true },
  { id: 'sonos-1', kind: 'sonos', name: 'Kitchen', model: 'Sonos One', hasScreen: false },
  { id: 'dlna-1', kind: 'dlna', name: 'Study Amp', model: null, hasScreen: false },
]

export const remoteDevice = (overrides: Partial<RemoteDevice> = {}): RemoteDevice => ({
  deviceId: 'device-desktop',
  name: 'Desktop on Windows',
  kind: 'Desktop',
  currentSong: song(),
  isPlaying: true,
  positionSeconds: 74,
  volume: 0.7,
  receivedAt: Date.now(),
  ...overrides,
})

/** Paper Moons as its page has it */
export const albumDetail = (overrides: Partial<GetAlbumDto> = {}): GetAlbumDto => ({
  ...album(),
  genre: 'Indie Pop',
  genres: ['Indie Pop', 'Dream Pop'],
  durationSeconds: albumSongs.reduce((total, s) => total + s.durationSeconds, 0),
  isFavourite: false,
  songs: albumSongs,
  ...overrides,
})

/** Late Night Drives as its page has it: songs from across the library */
export const playlistDetail = (overrides: Partial<GetPlaylistDto> = {}): GetPlaylistDto => ({
  ...playlist(),
  comment: 'For the drive home after midnight',
  ownerName: 'ben',
  canEdit: true,
  songs: albumSongs.map((s, i) => ({ ...s, artistName: artists[i % artists.length].name, artistId: artists[i % artists.length].id })),
  ...overrides,
})

const graphArtist = (deezerId: number, name: string, ring: number, fanCount: number, libraryArtist: ArtistSummaryItem | null = null): GraphArtistItem => ({
  deezerId,
  name,
  pictureUrl: coverArtUrl(`deezer-${deezerId}`, 120),
  fanCount,
  ring,
  libraryArtist,
})

/** The artist graph around The Lowlands: five related artists (two in the library), and a few of theirs */
export const artistGraph: GetArtistGraphDto = {
  centre: graphArtist(1, 'The Lowlands', 0, 48_200, artists[0]),
  artists: [
    graphArtist(2, 'Marlow Pike', 1, 31_900, artists[1]),
    graphArtist(3, 'Fenwick Lane', 1, 12_400),
    graphArtist(4, 'Harbour Wall', 1, 88_000),
    graphArtist(5, 'Neon Orchard', 1, 6_100, artists[2]),
    graphArtist(6, 'Paper Kites Club', 1, 240_500),
    graphArtist(7, 'Slow Lanterns', 2, 3_200),
    graphArtist(8, 'Weather Station', 2, 19_800),
    graphArtist(9, 'The Quiet Hours', 2, 51_000),
  ],
  links: [
    { fromId: 1, toId: 2 }, { fromId: 1, toId: 3 }, { fromId: 1, toId: 4 }, { fromId: 1, toId: 5 }, { fromId: 1, toId: 6 },
    { fromId: 3, toId: 7 }, { fromId: 4, toId: 8 }, { fromId: 6, toId: 9 }, { fromId: 2, toId: 3 },
  ],
}

export const topTracks: TopTrackItem[] = [
  { deezerId: 31, title: 'Glass Harbour', albumTitle: 'Weather Reports', durationSeconds: 214, coverUrl: coverArtUrl('deezer-album-31', 80), hasPreview: true },
  { deezerId: 32, title: 'North Light', albumTitle: 'Weather Reports', durationSeconds: 251, coverUrl: coverArtUrl('deezer-album-31', 80), hasPreview: true },
  { deezerId: 33, title: 'Undertow', albumTitle: 'Small Hours', durationSeconds: 189, coverUrl: coverArtUrl('deezer-album-33', 80), hasPreview: true },
  { deezerId: 34, title: 'Last Ferry (Live at the Old Fire Station)', albumTitle: null, durationSeconds: 302, coverUrl: null, hasPreview: false },
]

const harbourLights = [
  'Down where the water meets the wall', 'The harbour lights come on', 'One by one they find the tide', 'And hold it till the dawn', '',
  'I kept a lantern by the door', 'For every boat that came', 'You never saw it burning there', 'I left it all the same', '',
  'So I will wait', 'By the harbour lights', 'Till the morning finds us', 'On the other side',
]

/** Harbour Lights, a line every four seconds or so; the blank lines are gaps */
export const syncedLyrics: LyricsLineItem[] = harbourLights.map((text, i) => ({ startMs: 12_000 + i * 4_200, text }))

export const plainLyrics: LyricsLineItem[] = harbourLights.map((text) => ({ startMs: null, text }))

export const release = (overrides: Partial<ReleaseItem> = {}): ReleaseItem => ({
  guid: 'release-1',
  indexerId: 1,
  indexer: 'Soulseek',
  protocol: 'Soulseek',
  title: 'The Lowlands - Paper Moons (2024) [FLAC 24-96]',
  sizeBytes: 367_001_600,
  trackCount: 10,
  kbps: 905,
  quality: 'FLAC 24bit',
  seeders: null,
  leechers: null,
  rejections: [],
  ageHours: 30,
  sizeVerdict: 'Expected',
  isUnavailable: false,
  isRecommended: false,
  ...overrides,
})

export const releases: ReleaseItem[] = [
  release({ isRecommended: true }),
  release({ guid: 'release-2', indexer: 'Nyaa', protocol: 'Torrent', title: 'The Lowlands - Paper Moons [MP3 320]', sizeBytes: 98_000_000, kbps: 320, quality: 'MP3 320', seeders: 14, leechers: 2, ageHours: 400 }),
  release({ guid: 'release-3', indexer: 'NZBgeek', protocol: 'Usenet', title: 'The.Lowlands-Paper.Moons-WEB-2024', trackCount: 8, ageHours: 2_200 }),
  release({ guid: 'release-4', indexer: 'Nyaa', protocol: 'Torrent', title: 'The Lowlands - Paper Moons (FLAC, transcoded)', sizeBytes: 60_000_000, kbps: 140, sizeVerdict: 'SuspiciouslySmall', seeders: 0, leechers: 0, rejections: ['Not an upgrade for existing album file(s)'] }),
]

export const requestArtistAlbum = (overrides: Partial<RequestArtistAlbumItem> = {}): RequestArtistAlbumItem => ({
  foreignAlbumId: 'mb-album-1',
  title: 'Harbour Wall',
  albumType: 'Album',
  secondaryTypes: [],
  releaseDate: '2023-04-14',
  coverUrl: null,
  trackFileCount: 0,
  trackCount: 11,
  state: 'Missing',
  progress: null,
  monitored: true,
  libraryAlbumId: null,
  requestId: null,
  requestedBySomeoneElse: false,
  ...overrides,
})

export const requestArtistAlbums: RequestArtistAlbumItem[] = [
  requestArtistAlbum(),
  requestArtistAlbum({ foreignAlbumId: 'mb-album-2', title: 'Low Tide', releaseDate: '2021-09-03', state: 'Complete', trackFileCount: 10, trackCount: 10, libraryAlbumId: 'al-9' }),
  requestArtistAlbum({ foreignAlbumId: 'mb-album-3', title: 'Signal Fires', releaseDate: '2019-02-22', state: 'Downloading', progress: 0.42, requestId: 12 }),
  requestArtistAlbum({ foreignAlbumId: 'mb-album-4', title: 'Shoreline', albumType: 'EP', releaseDate: '2018-06-01', trackCount: 5, trackFileCount: 3, state: 'Partial', requestId: 13 }),
  requestArtistAlbum({ foreignAlbumId: 'mb-album-5', title: 'Glasshouse', albumType: 'Single', releaseDate: '2024-01-12', trackCount: 2, monitored: false, requestedBySomeoneElse: true }),
]

export const requestArtist = (overrides: Partial<GetRequestArtistDto> = {}): GetRequestArtistDto => ({
  foreignArtistId: 'mb-artist-1',
  name: 'Marlow Pike',
  disambiguation: 'UK indie band',
  artistType: 'Group',
  status: 'continuing',
  overview: 'Marlow Pike are a four-piece from the north-east coast, writing slow-building songs about harbour towns, night shifts and the sea. Their second album Low Tide was recorded in a disused lifeboat station over one winter, and their third is on its way.',
  genres: ['Indie', 'Rock', 'Shoegaze'],
  imageUrl: null,
  fanartUrl: null,
  monitored: false,
  monitoringNewReleases: false,
  libraryArtistId: null,
  lidarrUrl: null,
  requestId: null,
  refreshing: false,
  albums: requestArtistAlbums,
  ...overrides,
})

export const requestableArtist = (overrides: Partial<RequestableArtistItem> = {}): RequestableArtistItem => ({
  foreignArtistId: 'mb-artist-1',
  name: 'Marlow Pike',
  disambiguation: 'UK indie band',
  artistType: 'Group',
  imageUrl: null,
  genres: ['Indie', 'Rock'],
  libraryArtist: null,
  requestId: null,
  ...overrides,
})

export const requestableAlbum = (overrides: Partial<RequestableAlbumItem> = {}): RequestableAlbumItem => ({
  foreignAlbumId: 'mb-album-1',
  title: 'Harbour Wall',
  artistName: 'Marlow Pike',
  foreignArtistId: 'mb-artist-1',
  year: 2023,
  albumType: 'Album',
  coverUrl: null,
  libraryAlbumId: null,
  requestId: null,
  ...overrides,
})
