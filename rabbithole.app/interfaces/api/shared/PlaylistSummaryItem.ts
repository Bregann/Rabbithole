export interface PlaylistSummaryItem {
  id: string
  name: string
  coverArtId: string | null
  songCount: number
  durationSeconds: number
  /** When it was made in Navidrome, for sorting by recently added */
  createdAt: string | null
  /** When you last started it, for sorting by recently played; null when it isn't among your recent plays */
  lastPlayedAt: string | null
}
