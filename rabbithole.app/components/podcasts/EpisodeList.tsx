import EpisodeRow from '@/components/podcasts/EpisodeRow'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { View } from 'react-native'

interface EpisodeListProps {
  episodes: PodcastEpisodeItem[]
  showPodcast: boolean
  currentId: string | null
  onPlay: (_episode: PodcastEpisodeItem) => void
  onTogglePlayed: (_episode: PodcastEpisodeItem) => void
  /** Omit where downloads can't be kept */
  onDownload?: (_episode: PodcastEpisodeItem) => void
  onMore: (_episode: PodcastEpisodeItem, _anchor: MenuAnchor | null) => void
}

export default function EpisodeList({ episodes, showPodcast, currentId, onPlay, onTogglePlayed, onDownload, onMore }: EpisodeListProps) {
  return (
    <View>
      {episodes.map((episode) => (
        <EpisodeRow
          key={episode.id}
          episode={episode}
          showPodcast={showPodcast}
          isCurrent={episode.id === currentId}
          onPlay={() => onPlay(episode)}
          onTogglePlayed={() => onTogglePlayed(episode)}
          onDownload={onDownload !== undefined ? () => onDownload(episode) : undefined}
          onMore={(anchor) => onMore(episode, anchor)}
        />
      ))}
    </View>
  )
}
