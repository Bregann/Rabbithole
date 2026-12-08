import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GraphPoint } from '@/helpers/ui/graphHelper'
import { makeGraphStyles } from '@/styles/graphStyles'
import { Pressable, Text } from 'react-native'

interface GraphNodeProps {
  point: GraphPoint
  selected: boolean
  onPress: () => void
}

const LABEL_WIDTH = 110

/** An artist on the graph: their picture, sized by ring, dimmed when the library already has them */
export default function GraphNode({ point, selected, onPress }: GraphNodeProps) {
  const styles = useThemedStyles(makeGraphStyles)
  const { artist, radius } = point
  const owned = artist.libraryArtist !== null
  const size = radius * 2

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={owned ? `${artist.name}, in your library` : artist.name}
      style={[styles.node, { left: point.x - LABEL_WIDTH / 2, top: point.y - radius, width: LABEL_WIDTH }]}
    >
      <Cover
        coverArtId={null}
        imageUrl={artist.pictureUrl}
        size={size}
        radius={radius}
        fallbackIcon="person"
        style={[styles.nodeImage, selected && styles.nodeImageSelected, owned && !selected && styles.nodeImageOwned]}
      />
      {artist.ring < 2 || selected
        ? <Text style={[styles.nodeLabel, artist.ring === 0 && styles.nodeLabelCentre, owned && styles.nodeLabelOwned]} numberOfLines={1}>{artist.name}</Text>
        : null}
    </Pressable>
  )
}
