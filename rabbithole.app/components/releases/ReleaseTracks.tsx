import { trackCountLabel, trackCountMatches } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text } from 'react-native'

interface ReleaseTracksProps {
  release: ReleaseItem
  expectedTrackCount: number | null
}

/** Green when the track count matches the album, amber when it doesn't */
export default function ReleaseTracks({ release, expectedTrackCount }: ReleaseTracksProps) {
  const styles = useThemedStyles(makeReleaseStyles)
  const matches = trackCountMatches(release, expectedTrackCount)

  return (
    <Text style={[styles.fact, matches === true && styles.factGood, matches === false && styles.factBad]}>
      {trackCountLabel(release, expectedTrackCount)}
    </Text>
  )
}
