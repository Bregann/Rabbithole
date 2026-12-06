import QueueRow from '@/components/player/QueueRow'
import { useSongActions } from '@/context/songActionsContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface UpNextSheetProps {
  upcoming: SongItem[]
  upcomingStart: number
  onOpenQueue: () => void
  onPlayAt: (_index: number) => void
}

const SHOWN = 2

/** The strip at the bottom of the phone player: the next two songs. Tap it or swipe up for the whole queue. */
export default function UpNextSheet({ upcoming, upcomingStart, onOpenQueue, onPlayAt }: UpNextSheetProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { openSongActions } = useSongActions()

  return (
    <View style={styles.upNext}>
      <Pressable onPress={onOpenQueue} accessibilityRole="button" accessibilityLabel="Show the whole queue">
        <View style={styles.upNextHandle} />
        <View style={styles.upNextHeader}>
          <Text style={common.monoLabel}>UP NEXT · SWIPE UP FOR QUEUE</Text>
        </View>
      </Pressable>
      {upcoming.length === 0 && <Text style={styles.queueEmpty}>Nothing queued after this one.</Text>}
      {upcoming.slice(0, SHOWN).map((song, i) => (
        <QueueRow
          key={`${song.id}-${upcomingStart + i}`}
          song={song}
          compact
          onPress={() => onPlayAt(upcomingStart + i)}
          onMore={(anchor) => openSongActions({ song, anchor, queueIndex: upcomingStart + i })}
        />
      ))}
    </View>
  )
}
