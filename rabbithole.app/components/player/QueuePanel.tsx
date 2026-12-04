import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import QueueRow from '@/components/player/QueueRow'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, ScrollView, Text, View } from 'react-native'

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

export default function QueuePanel({ currentSong, upcoming, upcomingStart, onPlayAt, onRemoveAt, onClear, onClose }: QueuePanelProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.queuePanel} accessibilityLabel="Queue">
      <ScrollView contentContainerStyle={styles.queueContent}>
        <View style={styles.queueHeader}>
          <Text style={styles.queueTitle}>Queue</Text>
          <IconButton icon="close" label="Close queue" onPress={onClose} size={32} iconSize={18} colour={theme.colours.muted} />
        </View>

        <View style={styles.queueGroup}>
          <Text style={[common.monoLabel, common.monoLabelAccent]}>NOW PLAYING</Text>
          {currentSong === null
            ? <Text style={styles.queueEmpty}>Nothing playing. Pick something to start.</Text>
            : (
              <View style={styles.queueNowPlaying}>
                <Cover coverArtId={currentSong.coverArtId} size={56} radius={3} />
                <View style={styles.songText}>
                  <Text style={styles.queueNowTitle} numberOfLines={1}>{currentSong.title}</Text>
                  <Text style={styles.songArtist} numberOfLines={1}>{`${currentSong.artistName} · ${currentSong.albumName}`}</Text>
                </View>
              </View>
            )}
        </View>

        <View>
          <View style={styles.queueNextHeader}>
            <Text style={common.monoLabel}>NEXT UP</Text>
            {upcoming.length > 0 && (
              <Pressable onPress={onClear} accessibilityRole="button" hitSlop={8}>
                <Text style={styles.queueClear}>Clear</Text>
              </Pressable>
            )}
          </View>
          {upcoming.length === 0 && <Text style={styles.queueEmpty}>Nothing queued after this one.</Text>}
          {upcoming.map((song, i) => (
            <QueueRow
              key={`${song.id}-${upcomingStart + i}`}
              song={song}
              onPress={() => onPlayAt(upcomingStart + i)}
              onRemove={() => onRemoveAt(upcomingStart + i)}
            />
          ))}
        </View>
      </ScrollView>
    </View>
  )
}
