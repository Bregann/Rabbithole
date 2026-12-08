import { SearchRequestablesDto } from '@/interfaces/api/requests/SearchRequestablesDto'

export interface SearchSongAlbumDto {
  albumTitle: string | null
  query: string
  results: SearchRequestablesDto
}
