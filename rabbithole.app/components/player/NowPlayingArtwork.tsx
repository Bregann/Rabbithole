import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { View } from 'react-native'

interface NowPlayingArtworkProps {
  coverArtId: string | null
  size: number
}

/** The cover with the logo's rings echoing out either side of it */
export default function NowPlayingArtwork({ coverArtId, size }: NowPlayingArtworkProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const rings = [1.19, 1.09]

  return (
    <View style={[styles.artworkBand, { height: size }]}>
      {rings.map((scale) => (
        <View
          key={scale}
          pointerEvents="none"
          style={[styles.artworkRing, { width: size * scale, height: size * scale, borderRadius: (size * scale) / 2 }]}
        />
      ))}
      <Cover coverArtId={coverArtId} size={size} requestSize={600} radius={6} />
    </View>
  )
}
