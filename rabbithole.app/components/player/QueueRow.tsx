import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import CacheStatusLabel from '@/components/player/CacheStatusLabel'
import { useTheme } from '@/context/themeContext'
import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface QueueRowProps {
  song: SongItem
  compact?: boolean
  onPress: () => void
  onRemove?: () => void
  /** Right-click on desktop (anchored at the pointer) or long-press on Android */
  onMore?: (_anchor: MenuAnchor | null) => void
}

export default function QueueRow({ song, compact, onPress, onRemove, onMore }: QueueRowProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const contextMenu = useContextMenuProps(onMore)

  return (
    // No button role: on the web that renders a <button>, and the remove button can't nest inside one
    <Pressable
      onPress={onPress}
      accessibilityLabel={`Play ${song.title}`}
      style={({ pressed }) => [styles.queueRow, compact && styles.queueRowCompact, pressed && { opacity: 0.7 }]}
      {...contextMenu}
    >
      <Cover coverArtId={song.coverArtId} size={compact ? 34 : 36} radius={3} />
      <View style={styles.queueRowText}>
        <Text style={styles.queueRowTitle} numberOfLines={1}>{song.title}</Text>
        <Text style={styles.queueRowArtist} numberOfLines={1}>{song.artistName}</Text>
      </View>
      <CacheStatusLabel songId={song.id} />
      {onRemove !== undefined && (
        <IconButton icon="close" label={`Remove ${song.title} from the queue`} onPress={onRemove} size={28} iconSize={14} colour={theme.colours.subtle} />
      )}
    </Pressable>
  )
}
