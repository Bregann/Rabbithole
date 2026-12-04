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

export interface RecentlyPlayedItem {
  kind: RecentlyPlayedKind
  id: string
  name: string
  subtitle: string
  meta: string | null
  coverArtId: string | null
  playedAt: string
}
