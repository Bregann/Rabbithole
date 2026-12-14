import Cover from '@/components/common/Cover'
import { IconName } from '@/components/common/Icon'
import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, StyleProp, Text, View, ViewStyle } from 'react-native'

interface MediaTileProps {
  title: string
  subtitle: string
  meta?: string | null
  coverArtId: string | null
  badge?: string
  /** Round covers for artists */
  round?: boolean
  fallbackIcon?: IconName
  /** 0 to 1: a thin bar under the cover of how far through it the listener is; none at 0 */
  progress?: number
  /** Fixed width on phone shelves; omit to fill a grid cell */
  width?: number
  onPress: () => void
  /** Right-click on desktop (anchored at the pointer) or long-press on Android */
  onMore?: (_anchor: MenuAnchor | null) => void
  style?: StyleProp<ViewStyle>
}

export default function MediaTile({ title, subtitle, meta, coverArtId, badge, round, fallbackIcon, progress, width, onPress, onMore, style }: MediaTileProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const contextMenu = useContextMenuProps(onMore)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      // Named by what it shows: badge, title, subtitle and meta
      style={({ pressed }) => [styles.tile, width !== undefined && { width }, pressed && styles.buttonPressed, style]}
      {...contextMenu}
    >
      <Cover
        coverArtId={coverArtId}
        size={width}
        requestSize={300}
        radius={round ? 999 : 4}
        badge={badge}
        fallbackIcon={fallbackIcon}
      />
      {progress !== undefined && progress > 0 && (
        <View style={styles.tileProgressTrack}>
          <View style={[styles.tileProgressFill, { width: `${Math.round(Math.min(1, progress) * 100)}%` }]} />
        </View>
      )}
      <Text style={styles.tileTitle} numberOfLines={1}>{title}</Text>
      <Text style={styles.tileSubtitle} numberOfLines={1}>
        {subtitle}
        {meta ? <Text style={styles.tileMeta}>{`  ${meta}`}</Text> : null}
      </Text>
    </Pressable>
  )
}
