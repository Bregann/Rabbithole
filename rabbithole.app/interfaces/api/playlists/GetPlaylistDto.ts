import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetPlaylistDto {
  id: string
  name: string
  comment: string | null
  coverArtId: string | null
  ownerName: string
  canEdit: boolean
  songCount: number
  durationSeconds: number
  songs: SongItem[]
}
