import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetMadeForYouPlaylistDto {
  id: string
  name: string
  kind: string
  description: string | null
  createdAt: string
  songs: MadeForYouSongItem[]
}

export interface MadeForYouSongItem {
  title: string
  artistName: string
  albumName: string | null
  durationSeconds: number | null
  /** The release's cover from the Cover Art Archive, for songs that aren't in the library */
  coverUrl: string | null
  /** The library's copy, or null when the library doesn't have it */
  librarySong: SongItem | null
}
