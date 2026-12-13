import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { Text, View } from 'react-native'

interface EpisodeProgressProps {
  label: string
  /** 0 to 1; no bar at 0 */
  fraction: number
}

/** "23 MIN LEFT" with a thin bar of how far through the listener is */
export default function EpisodeProgress({ label, fraction }: EpisodeProgressProps) {
  const styles = useThemedStyles(makePodcastStyles)

  return (
    <View style={styles.episodeProgressRow}>
      {fraction > 0 && (
        <View style={styles.episodeProgressTrack}>
          <View style={[styles.episodeProgressFill, { width: `${Math.round(fraction * 100)}%` }]} />
        </View>
      )}
      <Text style={styles.episodeProgressLabel}>{label}</Text>
    </View>
  )
}
