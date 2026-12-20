import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import EpisodeProgress from '@/components/podcasts/EpisodeProgress'
import { useTheme } from '@/context/themeContext'
import { episodeDownloadLabel } from '@/helpers/ui/downloadHelper'
import { episodeKicker, episodeProgressFraction, episodeProgressLabel } from '@/helpers/ui/podcastHelper'
import { useDownloadStatus } from '@/hooks/downloads/useDownloadStatus'
import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { Pressable, Text, View } from 'react-native'

interface EpisodeRowProps {
  episode: PodcastEpisodeItem
  /** Lists across podcasts show each episode's podcast and artwork */
  showPodcast: boolean
  isCurrent: boolean
  onPlay: () => void
  onTogglePlayed: () => void
  /** Download it, or ask to remove its download. Omit where downloads can't be kept */
  onDownload?: () => void
  /** The "..." button, right-click on desktop or long-press on Android */
  onMore: (_anchor: MenuAnchor | null) => void
}

export default function EpisodeRow({ episode, showPodcast, isCurrent, onPlay, onTogglePlayed, onDownload, onMore }: EpisodeRowProps) {
  const styles = useThemedStyles(makePodcastStyles)
  const { theme } = useTheme()
  const { isDesktop } = useResponsive()
  const contextMenu = useContextMenuProps(onMore)
  const download = useDownloadStatus('episode', episode.id)
  // Played episodes fade back so the ones left to hear stand out: the artwork dims and the title is muted.
  // The text itself doesn't dim, as the smaller lines would be too faint to read. The buttons stay clear to unmark them
  const played = episode.isPlayed && !isCurrent

  return (
    // No button role: the buttons inside can't nest in a <button> on the web
    <Pressable
      onPress={onPlay}
      accessibilityLabel={`Play ${episode.title}`}
      style={({ pressed }) => [styles.episodeRow, pressed && styles.episodeRowPressed]}
      {...contextMenu}
    >
      {showPodcast && (
        <View style={played && styles.episodePlayed}>
          <Cover coverArtId={episode.coverArtId} size={isDesktop ? 64 : 52} radius={4} fallbackIcon="podcast" />
        </View>
      )}
      <View style={styles.episodeText}>
        <Text style={styles.episodeKicker} numberOfLines={1}>{episodeKicker(episode, showPodcast)}</Text>
        <Text
          style={[styles.episodeTitle, episode.isPlayed && styles.episodeTitlePlayed, isCurrent && styles.episodeTitleCurrent]}
          numberOfLines={2}
        >
          {episode.title}
        </Text>
        {episode.summary !== null && isDesktop && <Text style={styles.episodeSummary} numberOfLines={2}>{episode.summary}</Text>}
        <EpisodeProgress label={episodeProgressLabel(episode)} fraction={episodeProgressFraction(episode)} />
      </View>
      <View style={styles.episodeButtons}>
        <IconButton
          icon="check"
          label={episode.isPlayed ? 'Mark as not played' : 'Mark as played'}
          onPress={onTogglePlayed}
          size={36}
          iconSize={18}
          colour={episode.isPlayed ? theme.colours.accent : theme.colours.subtle}
        />
        {onDownload !== undefined && (
          <IconButton
            icon={download.state === 'downloaded' ? 'downloaded' : 'download'}
            label={episodeDownloadLabel(download)}
            onPress={onDownload}
            size={36}
            iconSize={18}
            colour={download.state === 'none' ? theme.colours.subtle : theme.colours.accent}
          />
        )}
        <IconButton icon="more" label="More options" onPress={() => onMore(null)} size={36} iconSize={18} colour={theme.colours.muted} />
      </View>
    </Pressable>
  )
}
