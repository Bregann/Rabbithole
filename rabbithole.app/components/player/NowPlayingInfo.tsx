import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { hasBylineLink, isLibrarySong } from '@/helpers/ui/playerHelper'
import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface NowPlayingInfoProps {
  song: SongItem | null
  onOpenNowPlaying: () => void
  onOpenArtist: () => void
  onToggleFavourite: () => void
  /** Right-click on the cover or title: the playing song's actions */
  onMore: (_anchor: MenuAnchor | null) => void
}

/** The left of the desktop player bar: cover, title, artist and heart */
export default function NowPlayingInfo({ song, onOpenNowPlaying, onOpenArtist, onToggleFavourite, onMore }: NowPlayingInfoProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const contextMenu = useContextMenuProps(onMore)

  if (song === null) {
    return (
      <View style={styles.barNowPlaying}>
        <Cover coverArtId={null} size={56} radius={3} />
        <Text style={styles.nothingPlaying}>Nothing playing</Text>
      </View>
    )
  }

  return (
    <View style={styles.barNowPlaying}>
      <Pressable onPress={onOpenNowPlaying} accessibilityRole="button" accessibilityLabel="Open now playing" {...contextMenu}>
        <Cover coverArtId={song.coverArtId} size={56} radius={3} />
      </Pressable>
      <View style={styles.songText}>
        <Pressable onPress={onOpenNowPlaying} accessibilityRole="link" {...contextMenu}>
          <Text style={styles.songTitle} numberOfLines={1}>{song.title}</Text>
        </Pressable>
        <Pressable onPress={onOpenArtist} accessibilityRole="link" disabled={!hasBylineLink(song)}>
          <Text style={styles.songArtist} numberOfLines={1}>{song.artistName}</Text>
        </Pressable>
      </View>
      {isLibrarySong(song) && (
        <IconButton
          icon={song.isFavourite ? 'heart' : 'heartOutline'}
          label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
          onPress={onToggleFavourite}
          iconSize={18}
          colour={song.isFavourite ? theme.colours.accent : theme.colours.muted}
        />
      )}
    </View>
  )
}
