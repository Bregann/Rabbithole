import { RecentlyPlayedKind } from '@/interfaces/api/enums/RecentlyPlayedKind'
import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetHomeDto {
  stats: HomeStatsItem
  recentlyPlayed: RecentlyPlayedItem[]
  recentlyAdded: AlbumSummaryItem[]
  onRepeat: SongItem[]
}

export interface HomeStatsItem {
  songCount: number
  albumCount: number
  artistCount: number
  newThisWeekCount: number
}

/** Something the user started playing: an album, playlist, artist, radio or a song on its own, newest first */
export interface RecentlyPlayedItem {
  kind: RecentlyPlayedKind
  /** The album, playlist, artist or song id; for a radio, its seed ("song:{id}", "album:{id}", "artist:{id}") */
  id: string
  name: string
  subtitle: string
  meta: string | null
  coverArtId: string | null
  playedAt: string
  /** Set for a song played on its own, so Home can play it again */
  song: SongItem | null
}
