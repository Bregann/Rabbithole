import QueueRow from '@/components/player/QueueRow'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface UpNextSheetProps {
  upcoming: SongItem[]
  upcomingStart: number
  expanded: boolean
  onToggleExpanded: () => void
  onPlayAt: (_index: number) => void
  onRemoveAt: (_index: number) => void
  onClear: () => void
}

/** The sheet at the bottom of the phone player: the next two songs, or the whole queue when opened */
export default function UpNextSheet({ upcoming, upcomingStart, expanded, onToggleExpanded, onPlayAt, onRemoveAt, onClear }: UpNextSheetProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const common = useThemedStyles(makeCommonStyles)
  const shown = expanded ? upcoming : upcoming.slice(0, 2)

  return (
    <View style={styles.upNext}>
      <Pressable onPress={onToggleExpanded} accessibilityRole="button" accessibilityLabel={expanded ? 'Show less of the queue' : 'Show the whole queue'}>
        <View style={styles.upNextHandle} />
        <View style={styles.upNextHeader}>
          <Text style={common.monoLabel}>{expanded ? 'UP NEXT · TAP TO CLOSE' : 'UP NEXT · TAP FOR QUEUE'}</Text>
          {expanded && upcoming.length > 0 && (
            <Pressable onPress={onClear} accessibilityRole="button" hitSlop={8}>
              <Text style={styles.queueClear}>Clear</Text>
            </Pressable>
          )}
        </View>
      </Pressable>
      {upcoming.length === 0 && <Text style={styles.queueEmpty}>Nothing queued after this one.</Text>}
      {shown.map((song, i) => (
        <QueueRow
          key={`${song.id}-${upcomingStart + i}`}
          song={song}
          compact
          onPress={() => onPlayAt(upcomingStart + i)}
          onRemove={expanded ? () => onRemoveAt(upcomingStart + i) : undefined}
        />
      ))}
    </View>
  )
}
