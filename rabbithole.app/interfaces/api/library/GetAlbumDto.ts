import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetAlbumDto {
  id: string
  name: string
  artistName: string
  artistId: string | null
  coverArtId: string | null
  year: number | null
  genre: string | null
  songCount: number
  durationSeconds: number
  isFavourite: boolean
  songs: SongItem[]
}
