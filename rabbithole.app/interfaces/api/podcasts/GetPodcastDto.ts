import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'

export interface GetPodcastDto {
  id: number
  feedUrl: string
  title: string
  author: string | null
  description: string | null
  websiteUrl: string | null
  coverArtId: string | null
  isSubscribed: boolean
  lastRefreshedAt: string
  episodes: PodcastEpisodeItem[]
}
