import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { Pressable, Text } from 'react-native'

interface TopArtistTileProps {
  name: string
  meta: string
  coverArtId: string | null
  /** False when the library doesn't have the artist: the tile can't open a page then */
  inLibrary: boolean
  /** An artist the library doesn't have can still open the artist graph */
  explorable?: boolean
  /** Fixed width on phone shelves; omit to fill a grid cell */
  width?: number
  onPress: () => void
}

export default function TopArtistTile({ name, meta, coverArtId, inLibrary, explorable, width, onPress }: TopArtistTileProps) {
  const pressable = inLibrary || explorable === true
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeDiscoverStyles)

  return (
    <Pressable
      onPress={onPress}
      disabled={!pressable}
      accessibilityRole={pressable ? 'link' : 'text'}
      accessibilityLabel={inLibrary ? `${name}, ${meta}` : `${name}, ${meta}, not in your library`}
      style={({ pressed }) => [commonStyles.tile, styles.artistTile, width !== undefined && { width }, pressed && commonStyles.buttonPressed]}
    >
      <Cover coverArtId={coverArtId} size={width} requestSize={300} radius={999} fallbackIcon="person" />
      <Text style={styles.artistName} numberOfLines={1}>{name}</Text>
      <Text style={[styles.artistMeta, !inLibrary && styles.artistMetaMissing]} numberOfLines={1}>{inLibrary ? meta : explorable === true ? 'NOT IN YOUR LIBRARY · EXPLORE' : 'NOT IN YOUR LIBRARY'}</Text>
    </Pressable>
  )
}
