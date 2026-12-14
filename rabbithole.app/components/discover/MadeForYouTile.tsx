import MadeForYouCover from '@/components/discover/MadeForYouCover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text } from 'react-native'

interface MadeForYouTileProps {
  title: string
  subtitle: string
  coverLabel: string
  coverVariant: number
  /** Fixed width on phone shelves; omit to fill a grid cell */
  width?: number
  onPress: () => void
}

export default function MadeForYouTile({ title, subtitle, coverLabel, coverVariant, width, onPress }: MadeForYouTileProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      // Named by its title and subtitle; the cover's word is hidden from screen readers
      style={({ pressed }) => [styles.tile, width !== undefined && { width }, pressed && styles.buttonPressed]}
    >
      <MadeForYouCover label={coverLabel} variant={coverVariant} size={width} />
      <Text style={styles.tileTitle} numberOfLines={1}>{title}</Text>
      <Text style={styles.tileSubtitle} numberOfLines={1}>{subtitle}</Text>
    </Pressable>
  )
}
