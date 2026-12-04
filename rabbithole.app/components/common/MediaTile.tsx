import Cover from '@/components/common/Cover'
import { IconName } from '@/components/common/Icon'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, StyleProp, Text, ViewStyle } from 'react-native'

interface MediaTileProps {
  title: string
  subtitle: string
  meta?: string | null
  coverArtId: string | null
  badge?: string
  /** Round covers for artists */
  round?: boolean
  fallbackIcon?: IconName
  /** Fixed width on phone shelves; omit to fill a grid cell */
  width?: number
  onPress: () => void
  style?: StyleProp<ViewStyle>
}

export default function MediaTile({ title, subtitle, meta, coverArtId, badge, round, fallbackIcon, width, onPress, style }: MediaTileProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      accessibilityLabel={`${title}, ${subtitle}`}
      style={({ pressed }) => [styles.tile, width !== undefined && { width }, pressed && styles.buttonPressed, style]}
    >
      <Cover
        coverArtId={coverArtId}
        size={width}
        requestSize={300}
        radius={round ? 999 : 4}
        badge={badge}
        fallbackIcon={fallbackIcon}
      />
      <Text style={styles.tileTitle} numberOfLines={1}>{title}</Text>
      <Text style={styles.tileSubtitle} numberOfLines={1}>
        {subtitle}
        {meta ? <Text style={styles.tileMeta}>{`  ${meta}`}</Text> : null}
      </Text>
    </Pressable>
  )
}
