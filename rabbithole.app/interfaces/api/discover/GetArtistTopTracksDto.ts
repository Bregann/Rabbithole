export interface GetArtistTopTracksDto {
  tracks: TopTrackItem[]
}

export interface TopTrackItem {
  deezerId: number
  title: string
  albumTitle: string | null
  durationSeconds: number
  coverUrl: string | null
  hasPreview: boolean
}
