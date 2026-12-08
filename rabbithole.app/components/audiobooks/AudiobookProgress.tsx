import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { Text, View } from 'react-native'

interface AudiobookProgressProps {
  label: string
  /** 0 to 1; no bar at 0 */
  fraction: number
}

/** "2 HR 10 MIN LEFT" with a bar of how far through the book the listener is */
export default function AudiobookProgress({ label, fraction }: AudiobookProgressProps) {
  const styles = useThemedStyles(makeAudiobookStyles)

  return (
    <View style={styles.progressRow}>
      {fraction > 0 && (
        <View style={styles.progressTrack}>
          <View style={[styles.progressFill, { width: `${Math.round(fraction * 100)}%` }]} />
        </View>
      )}
      <Text style={styles.progressLabel}>{label}</Text>
    </View>
  )
}
