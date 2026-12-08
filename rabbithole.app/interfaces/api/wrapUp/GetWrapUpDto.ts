import { AlbumSummaryItem } from '@/interfaces/api/shared/AlbumSummaryItem'
import { ArtistSummaryItem } from '@/interfaces/api/shared/ArtistSummaryItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'

/** A year of listening, counted in the listener's time zone */
export interface GetWrapUpDto {
  year: number
  /** False while the year is still going, so the page can say "so far" */
  isFinished: boolean
  listenCount: number
  minutes: number
  songCount: number
  artistCount: number
  albumCount: number
  daysListened: number
  topArtists: WrapUpTopArtistItem[]
  topSongs: WrapUpTopSongItem[]
  topAlbums: WrapUpTopAlbumItem[]
  /** January to December */
  months: WrapUpMonthItem[]
  /** Minutes in each hour of the day, midnight first */
  hourMinutes: number[]
  /** Minutes on each day of the week, Monday first */
  weekdayMinutes: number[]
  busiestDay: WrapUpDayItem | null
  longestStreak: WrapUpStreakItem | null
  firstListen: WrapUpFirstListenItem | null
}

export interface WrapUpTopArtistItem {
  name: string
  listenCount: number
  minutes: number
  /** The artist in the library, when it's there */
  artist: ArtistSummaryItem | null
}

export interface WrapUpTopSongItem {
  title: string
  artistName: string
  albumName: string | null
  listenCount: number
  minutes: number
  /** The song in the library, when it's there, so it can be played */
  song: SongItem | null
}

export interface WrapUpTopAlbumItem {
  name: string
  artistName: string
  listenCount: number
  minutes: number
  /** The album in the library, when it's there */
  album: AlbumSummaryItem | null
}

export interface WrapUpMonthItem {
  /** 1 to 12 */
  month: number
  listenCount: number
  minutes: number
}

export interface WrapUpDayItem {
  /** yyyy-MM-dd */
  date: string
  listenCount: number
  minutes: number
}

export interface WrapUpStreakItem {
  days: number
  /** yyyy-MM-dd */
  startDate: string
  /** yyyy-MM-dd */
  endDate: string
}

export interface WrapUpFirstListenItem {
  title: string
  artistName: string
  /** UTC */
  listenedAt: string
}
