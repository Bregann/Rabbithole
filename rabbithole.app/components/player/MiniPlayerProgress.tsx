import { usePlayerProgress } from '@/context/playerContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { View } from 'react-native'

export default function MiniPlayerProgress() {
  const styles = useThemedStyles(makePlayerStyles)
  const { position, duration } = usePlayerProgress()
  const fraction = duration > 0 ? Math.min(1, position / duration) : 0

  return (
    <View style={styles.miniProgressTrack} pointerEvents="none">
      <View style={[styles.miniProgressFill, { width: `${fraction * 100}%` }]} />
    </View>
  )
}
