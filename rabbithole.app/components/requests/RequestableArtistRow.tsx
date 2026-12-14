import Cover from '@/components/common/Cover'
import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestableArtistItem } from '@/interfaces/api/requests/SearchRequestablesDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Pressable, Text, View } from 'react-native'

interface RequestableArtistRowProps {
  artist: RequestableArtistItem
  onOpen: (_foreignArtistId: string) => void
}

/** An artist Lidarr found; opening them shows their discography and what's missing */
export default function RequestableArtistRow({ artist, onOpen }: RequestableArtistRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { theme } = useTheme()
  const meta = [artist.artistType, artist.disambiguation, ...artist.genres.slice(0, 3)]
    .filter((part) => part !== null && part !== '')
    .join(' · ')
  const badge = artist.requestId !== null ? 'REQUESTED' : artist.libraryArtist !== null ? 'IN YOUR LIBRARY' : null

  return (
    // Named from what it shows, so a screen reader reads the same words as are on screen
    <Pressable style={styles.row} onPress={() => onOpen(artist.foreignArtistId)} accessibilityRole="link" accessibilityHint="Opens their discography">
      <Cover coverArtId={null} imageUrl={artist.imageUrl} size={64} radius={32} fallbackIcon="person" />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{artist.name}</Text>
        <Text style={styles.rowMeta} numberOfLines={1}>{meta === '' ? 'Artist' : meta}</Text>
      </View>
      {badge !== null && <Text style={styles.badge}>{badge}</Text>}
      <Icon name="chevronRight" size={18} colour={theme.colours.subtle} />
    </Pressable>
  )
}
