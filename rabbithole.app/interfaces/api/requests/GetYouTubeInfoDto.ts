/** What a pasted YouTube link is, shown before it's downloaded */
export interface GetYouTubeInfoDto {
  title: string
  /** The artist for YouTube Music, else the channel */
  channel: string | null
  thumbnailUrl: string | null
  isPlaylist: boolean
  /** A video's length; null for a playlist */
  durationSeconds: number | null
  /** How many videos will be saved: 1 for a video, up to the limit for a playlist */
  itemCount: number
  /** How many videos the whole playlist has, when that's more than will be saved */
  totalCount: number | null
}
