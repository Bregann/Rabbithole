import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { Pressable, Text, View } from 'react-native'

interface WrapUpSongRowProps {
  rank: number
  title: string
  artistName: string
  meta: string
  coverArtId: string | null
  /** False when the library doesn't have the song: it can't be played then */
  inLibrary: boolean
  isPlaying: boolean
  onPress: () => void
}

export default function WrapUpSongRow({ rank, title, artistName, meta, coverArtId, inLibrary, isPlaying, onPress }: WrapUpSongRowProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeWrapUpStyles)

  return (
    <Pressable
      onPress={onPress}
      disabled={!inLibrary}
      accessibilityRole={inLibrary ? 'button' : 'text'}
      accessibilityLabel={`Number ${rank}, ${title} by ${artistName}, ${meta}${inLibrary ? '' : ', not in your library'}`}
      style={({ pressed }) => [styles.songRow, pressed && commonStyles.buttonPressed]}
    >
      <Text style={[styles.songRank, rank === 1 && styles.songRankTop]}>{rank}</Text>
      <View style={!inLibrary && styles.missing}>
        <Cover coverArtId={coverArtId} size={44} radius={4} fallbackIcon="disc" />
      </View>
      <View style={[styles.songText, !inLibrary && styles.missing]}>
        <Text style={[styles.songTitle, isPlaying && styles.songTitlePlaying]} numberOfLines={1}>{title}</Text>
        <Text style={styles.songArtist} numberOfLines={1}>{artistName}</Text>
      </View>
      <Text style={styles.songMeta}>{inLibrary ? meta : `${meta}\nNOT IN YOUR LIBRARY`}</Text>
    </Pressable>
  )
}
