export interface AlbumSummaryItem {
  id: string
  name: string
  artistName: string
  artistId: string | null
  coverArtId: string | null
  year: number | null
  songCount: number
}
