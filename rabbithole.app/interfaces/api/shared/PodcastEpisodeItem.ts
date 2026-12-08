export interface PodcastEpisodeItem {
  /** The media id, e.g. episode-12, used by the stream and cover art endpoints */
  id: string
  podcastId: number
  podcastTitle: string
  title: string
  summary: string | null
  publishedAt: string
  durationSeconds: number
  coverArtId: string | null
  contentType: string | null
  positionSeconds: number
  isPlayed: boolean
}
