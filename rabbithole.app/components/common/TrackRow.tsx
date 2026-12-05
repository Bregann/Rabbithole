import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { useResponsive } from '@/hooks/useResponsive'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text, View } from 'react-native'

interface TrackRowProps {
  song: SongItem
  /** Shown in the number column; omit to hide the column */
  number?: number
  /** "On repeat" uses big faint numbers */
  bigNumber?: boolean
  showCover?: boolean
  showAlbum?: boolean
  /** Replaces the duration, e.g. "12 plays" */
  trailingLabel?: string
  isCurrent: boolean
  onPress: () => void
  onToggleFavourite?: () => void
  onMore?: () => void
}

export default function TrackRow({ song, number, bigNumber, showCover, showAlbum, trailingLabel, isCurrent, onPress, onToggleFavourite, onMore }: TrackRowProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const { isDesktop } = useResponsive()

  return (
    // No button role: on the web that renders a <button>, and the favourite/more buttons can't nest inside one.
    // The row is still focusable and plays on Enter.
    <Pressable
      onPress={onPress}
      accessibilityLabel={`Play ${song.title} by ${song.artistName}`}
      style={({ pressed }) => [styles.trackRow, pressed && styles.trackRowPressed]}
    >
      {number !== undefined && (
        <Text style={[bigNumber ? styles.trackIndexBig : styles.trackIndex, isCurrent && styles.trackTitleCurrent]}>{number}</Text>
      )}
      {showCover && <Cover coverArtId={song.coverArtId} size={40} radius={3} />}
      <View style={styles.trackText}>
        <Text style={[styles.trackTitle, isCurrent && styles.trackTitleCurrent]} numberOfLines={1}>{song.title}</Text>
        <Text style={styles.trackArtist} numberOfLines={1}>{song.artistName}</Text>
      </View>
      {showAlbum && isDesktop && <Text style={styles.trackAlbum} numberOfLines={1}>{song.albumName}</Text>}
      {onToggleFavourite !== undefined && (isDesktop || song.isFavourite) && (
        <IconButton
          icon={song.isFavourite ? 'heart' : 'heartOutline'}
          label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
          onPress={onToggleFavourite}
          size={32}
          iconSize={16}
          colour={song.isFavourite ? theme.colours.accent : theme.colours.subtle}
        />
      )}
      {trailingLabel !== undefined
        ? <Text style={styles.trackMono}>{trailingLabel}</Text>
        : <Text style={styles.trackDuration}>{formatDuration(song.durationSeconds)}</Text>}
      {onMore !== undefined && (
        <IconButton icon="more" label="More options" onPress={onMore} size={32} iconSize={18} colour={theme.colours.muted} />
      )}
    </Pressable>
  )
}
