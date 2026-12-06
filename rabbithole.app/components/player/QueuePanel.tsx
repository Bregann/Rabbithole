import IconButton from '@/components/common/IconButton'
import QueueContent from '@/components/player/QueueContent'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { ScrollView, Text, View } from 'react-native'

interface QueuePanelProps {
  currentSong: SongItem | null
  upcoming: SongItem[]
  /** Queue index of upcoming[0] */
  upcomingStart: number
  onPlayAt: (_index: number) => void
  onRemoveAt: (_index: number) => void
  onClear: () => void
  onClose: () => void
}

/** The desktop's queue, docked on the right */
export default function QueuePanel({ onClose, ...content }: QueuePanelProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.queuePanel} accessibilityLabel="Queue">
      <ScrollView contentContainerStyle={styles.queueContent}>
        <View style={styles.queueHeader}>
          <Text style={styles.queueTitle}>Queue</Text>
          <IconButton icon="close" label="Close queue" onPress={onClose} size={32} iconSize={18} colour={theme.colours.muted} />
        </View>
        <QueueContent {...content} />
      </ScrollView>
    </View>
  )
}
