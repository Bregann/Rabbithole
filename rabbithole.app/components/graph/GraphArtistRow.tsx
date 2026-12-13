import Cover from '@/components/common/Cover'
import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { fansLabel, ringLabel } from '@/helpers/ui/graphHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GraphArtistItem } from '@/interfaces/api/discover/GetArtistGraphDto'
import { makeGraphStyles } from '@/styles/graphStyles'
import { Pressable, Text, View } from 'react-native'

interface GraphArtistRowProps {
  artist: GraphArtistItem
  onPress: () => void
}

/** The graph as a list, for phones */
export default function GraphArtistRow({ artist, onPress }: GraphArtistRowProps) {
  const styles = useThemedStyles(makeGraphStyles)
  const { theme } = useTheme()
  const owned = artist.libraryArtist !== null

  return (
    <Pressable onPress={onPress} accessibilityRole="button" accessibilityLabel={artist.name} style={styles.row}>
      <Cover coverArtId={null} imageUrl={artist.pictureUrl} size={48} radius={24} fallbackIcon="person" />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{artist.name}</Text>
        <Text style={owned ? styles.rowOwned : styles.rowMeta} numberOfLines={1}>{owned ? 'IN YOUR LIBRARY' : `${ringLabel(artist.ring)} · ${fansLabel(artist.fanCount)}`}</Text>
      </View>
      <Icon name="chevronRight" size={18} colour={theme.colours.faint} />
    </Pressable>
  )
}
