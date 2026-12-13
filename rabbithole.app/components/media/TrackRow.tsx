import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import TrackLink from '@/components/media/TrackLink'
import { useTheme } from '@/context/themeContext'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { hasBylineLink } from '@/helpers/ui/playerHelper'
import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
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
  /** Makes the artist name a link (desktop only: on a phone the whole row plays). Omit on the artist's own page */
  onOpenArtist?: () => void
  /** Makes the album name a link (desktop only). Omit on the album's own page */
  onOpenAlbum?: () => void
  /** The "..." button (no anchor), right-click on desktop (anchored at the pointer) or long-press on Android */
  onMore?: (_anchor: MenuAnchor | null) => void
  /** A "+" button, e.g. to add a suggested song to the playlist it was suggested for */
  onAdd?: () => void
  addLabel?: string
  addDisabled?: boolean
}

export default function TrackRow({ song, number, bigNumber, showCover, showAlbum, trailingLabel, isCurrent, onPress, onToggleFavourite, onOpenArtist, onOpenAlbum, onMore, onAdd, addLabel = 'Add', addDisabled }: TrackRowProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const { isDesktop } = useResponsive()
  const contextMenu = useContextMenuProps(onMore)
  const artistLink = isDesktop && hasBylineLink(song) ? onOpenArtist : undefined
  const albumLink = isDesktop && song.albumId !== null ? onOpenAlbum : undefined

  return (
    // No button role: on the web that renders a <button>, and the favourite/more buttons can't nest inside one.
    // The row is still focusable and plays on Enter.
    <Pressable
      onPress={onPress}
      accessibilityLabel={`Play ${song.title} by ${song.artistName}`}
      style={({ pressed }) => [styles.trackRow, pressed && styles.trackRowPressed]}
      {...contextMenu}
    >
      {number !== undefined && (
        <Text style={[bigNumber ? styles.trackIndexBig : styles.trackIndex, isCurrent && styles.trackTitleCurrent]}>{number}</Text>
      )}
      {showCover && <Cover coverArtId={song.coverArtId} size={40} radius={3} />}
      <View style={styles.trackText}>
        <Text style={[styles.trackTitle, isCurrent && styles.trackTitleCurrent]} numberOfLines={1}>{song.title}</Text>
        <TrackLink label={song.artistName} textStyle={styles.trackArtist} onPress={artistLink} />
      </View>
      {showAlbum && isDesktop && (
        <View style={styles.trackAlbum}>
          <TrackLink label={song.albumName} textStyle={styles.trackArtist} onPress={albumLink} />
        </View>
      )}
      {onToggleFavourite !== undefined && song.kind === 'Song' && (isDesktop || song.isFavourite) && (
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
      {onAdd !== undefined && (
        <IconButton icon="plus" label={addLabel} onPress={onAdd} disabled={addDisabled} size={32} iconSize={18} colour={theme.colours.accent} />
      )}
      {onMore !== undefined && (
        <IconButton icon="more" label="More options" onPress={() => onMore(null)} size={32} iconSize={18} colour={theme.colours.muted} />
      )}
    </Pressable>
  )
}
