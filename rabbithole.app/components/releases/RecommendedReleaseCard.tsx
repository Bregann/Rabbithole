import Button from '@/components/common/Button'
import ProtocolBadge from '@/components/releases/ProtocolBadge'
import ReleasePeers from '@/components/releases/ReleasePeers'
import ReleaseSize from '@/components/releases/ReleaseSize'
import ReleaseTracks from '@/components/releases/ReleaseTracks'
import { recommendationReasons } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text, View } from 'react-native'

interface RecommendedReleaseCardProps {
  release: ReleaseItem
  expectedTrackCount: number | null
  grabbing: boolean
  onGrab: (_release: ReleaseItem) => void
}

/** The release Rabbithole would pick: right track count, a size that fits its format, the best quality, Soulseek first */
export default function RecommendedReleaseCard({ release, expectedTrackCount, grabbing, onGrab }: RecommendedReleaseCardProps) {
  const styles = useThemedStyles(makeReleaseStyles)

  return (
    <View style={styles.recommended} accessibilityLabel={`Recommended: ${release.title}`}>
      <View style={styles.recommendedTop}>
        <Text style={styles.recommendedLabel}>RECOMMENDED</Text>
        <ProtocolBadge protocol={release.protocol} />
        <Text style={styles.releaseIndexer}>{release.indexer.toUpperCase()}</Text>
      </View>
      <Text style={styles.recommendedTitle}>{release.title}</Text>
      <Text style={styles.recommendedReasons}>{recommendationReasons(release, expectedTrackCount).join(' · ')}</Text>
      <View style={styles.recommendedFacts}>
        <ReleaseTracks release={release} expectedTrackCount={expectedTrackCount} />
        <ReleaseSize release={release} />
        {release.seeders !== null && <ReleasePeers release={release} />}
      </View>
      <View style={styles.recommendedActions}>
        <Button label="Grab this release" variant="primary" icon="download" onPress={() => onGrab(release)} loading={grabbing} />
      </View>
    </View>
  )
}
