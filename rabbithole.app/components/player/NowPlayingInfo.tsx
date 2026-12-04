import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface NowPlayingInfoProps {
  song: SongItem | null
  onOpenNowPlaying: () => void
  onOpenArtist: () => void
  onToggleFavourite: () => void
}

/** The left of the desktop player bar: cover, title, artist and heart */
export default function NowPlayingInfo({ song, onOpenNowPlaying, onOpenArtist, onToggleFavourite }: NowPlayingInfoProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()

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
      <Pressable onPress={onOpenNowPlaying} accessibilityRole="button" accessibilityLabel="Open now playing">
        <Cover coverArtId={song.coverArtId} size={56} radius={3} />
      </Pressable>
      <View style={styles.songText}>
        <Pressable onPress={onOpenNowPlaying} accessibilityRole="link">
          <Text style={styles.songTitle} numberOfLines={1}>{song.title}</Text>
        </Pressable>
        <Pressable onPress={onOpenArtist} accessibilityRole="link" disabled={song.artistId === null}>
          <Text style={styles.songArtist} numberOfLines={1}>{song.artistName}</Text>
        </Pressable>
      </View>
      <IconButton
        icon={song.isFavourite ? 'heart' : 'heartOutline'}
        label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
        onPress={onToggleFavourite}
        iconSize={18}
        colour={song.isFavourite ? theme.colours.accent : theme.colours.muted}
      />
    </View>
  )
}
