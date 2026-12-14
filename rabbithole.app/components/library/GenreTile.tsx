import { pluralise } from '@/helpers/ui/formatHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GenreItem } from '@/interfaces/api/library/GetGenresDto'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { Pressable, Text, View } from 'react-native'

interface GenreTileProps {
  genre: GenreItem
  onPress: () => void
}

export default function GenreTile({ genre, onPress }: GenreTileProps) {
  const styles = useThemedStyles(makeLibraryStyles)
  const common = useThemedStyles(makeCommonStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      style={({ pressed }) => [styles.genreTile, pressed && common.buttonPressed]}
    >
      <Text style={styles.genreName} numberOfLines={2}>{genre.name}</Text>
      {/* Songs and albums on their own lines, so a narrow tile never cuts the counts off */}
      <View>
        <Text style={styles.genreMeta} numberOfLines={1}>{pluralise(genre.songCount, 'SONG')}</Text>
        <Text style={styles.genreMeta} numberOfLines={1}>{pluralise(genre.albumCount, 'ALBUM')}</Text>
      </View>
    </Pressable>
  )
}
