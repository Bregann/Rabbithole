import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { Text, View } from 'react-native'

interface UploadProgressBarProps {
  label: string
  /** 0 to 1 */
  fraction: number
}

/** How much of the book has been sent, with what's happening under it */
export default function UploadProgressBar({ label, fraction }: UploadProgressBarProps) {
  const styles = useThemedStyles(makeAudiobookStyles)

  return (
    <View style={styles.uploadProgress} accessibilityRole="progressbar" accessibilityLabel="Upload progress" aria-valuemin={0} aria-valuemax={100} aria-valuenow={Math.round(fraction * 100)}>
      <View style={styles.progressTrack}>
        <View style={[styles.progressFill, { width: `${Math.round(fraction * 100)}%` }]} />
      </View>
      <Text style={styles.progressLabel}>{label}</Text>
    </View>
  )
}
