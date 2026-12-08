import Cover from '@/components/common/Cover'
import QueueRow from '@/components/player/QueueRow'
import { useSongActions } from '@/context/songActionsContext'
import { songByline } from '@/helpers/ui/playerHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface QueueContentProps {
  currentSong: SongItem | null
  upcoming: SongItem[]
  /** Queue index of upcoming[0] */
  upcomingStart: number
  onPlayAt: (_index: number) => void
  onRemoveAt: (_index: number) => void
  onClear: () => void
}

/** Now playing and the songs after it: the body of the desktop queue panel and the phone's queue sheet */
export default function QueueContent({ currentSong, upcoming, upcomingStart, onPlayAt, onRemoveAt, onClear }: QueueContentProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { openSongActions } = useSongActions()

  return (
    <>
      <View style={styles.queueGroup}>
        <Text style={[common.monoLabel, common.monoLabelAccent]}>NOW PLAYING</Text>
        {currentSong === null
          ? <Text style={styles.queueEmpty}>Nothing playing. Pick something to start.</Text>
          : (
            <View style={styles.queueNowPlaying}>
              <Cover coverArtId={currentSong.coverArtId} size={56} radius={3} />
              <View style={styles.songText}>
                <Text style={styles.queueNowTitle} numberOfLines={1}>{currentSong.title}</Text>
                <Text style={styles.songArtist} numberOfLines={1}>{songByline(currentSong)}</Text>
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
            onMore={(anchor) => openSongActions({ song, anchor, queueIndex: upcomingStart + i })}
          />
        ))}
      </View>
    </>
  )
}
