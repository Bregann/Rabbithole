export interface SearchPodcastsDto {
  results: PodcastSearchResultItem[]
}

export interface PodcastSearchResultItem {
  feedUrl: string
  title: string
  author: string | null
  /** The directory's own artwork link, shown before the podcast is followed */
  imageUrl: string | null
  /** Set when someone in the household already follows this feed */
  podcastId: number | null
  isSubscribed: boolean
}
