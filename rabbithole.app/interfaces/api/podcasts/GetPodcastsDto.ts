import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'

export interface GetPodcastsDto {
  canSearch: boolean
  podcasts: PodcastSummaryItem[]
  inProgress: PodcastEpisodeItem[]
  latest: PodcastEpisodeItem[]
}

export interface PodcastSummaryItem {
  id: number
  title: string
  author: string | null
  coverArtId: string | null
  unplayedCount: number
  latestEpisodeAt: string | null
}
