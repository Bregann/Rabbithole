import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { View } from 'react-native'

interface CoverCollageProps {
  /** Up to four; one fills the square, fewer than four fall back to the first */
  coverArtIds: string[]
  size: number
}

/** A square of four album covers, or one when there aren't four */
export default function CoverCollage({ coverArtIds, size }: CoverCollageProps) {
  const styles = useThemedStyles(makeLibraryStyles)

  if (coverArtIds.length < 4) {
    return <Cover coverArtId={coverArtIds[0] ?? null} size={size} radius={6} />
  }

  return (
    <View style={[styles.collage, { width: size, height: size }]}>
      {coverArtIds.slice(0, 4).map((coverArtId) => (
        <View key={coverArtId} style={styles.collageCell}>
          <Cover coverArtId={coverArtId} size={size / 2} radius={0} />
        </View>
      ))}
    </View>
  )
}
