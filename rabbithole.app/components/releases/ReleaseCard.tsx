import Button from '@/components/common/Button'
import ProtocolBadge from '@/components/releases/ProtocolBadge'
import ReleasePeers from '@/components/releases/ReleasePeers'
import ReleaseSize from '@/components/releases/ReleaseSize'
import ReleaseTracks from '@/components/releases/ReleaseTracks'
import { formatAge } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text, View } from 'react-native'

interface ReleaseCardProps {
  release: ReleaseItem
  expectedTrackCount: number | null
  grabbing: boolean
  disabled: boolean
  onGrab: (_release: ReleaseItem) => void
}

/** A release on a phone, where the table's columns don't fit */
export default function ReleaseCard({ release, expectedTrackCount, grabbing, disabled, onGrab }: ReleaseCardProps) {
  const styles = useThemedStyles(makeReleaseStyles)

  return (
    <View style={styles.card}>
      <View style={styles.cardTop}>
        <ProtocolBadge protocol={release.protocol} />
        <Text style={styles.releaseIndexer} numberOfLines={1}>{`${release.indexer.toUpperCase()} · ${formatAge(release.ageHours)}`}</Text>
        {release.isRecommended && <Text style={styles.recommendedTag}>RECOMMENDED</Text>}
      </View>
      <Text style={[styles.releaseTitle, release.isUnavailable && styles.titleUnavailable]} numberOfLines={3}>{release.title}</Text>
      <View style={styles.cardFacts}>
        <Text style={styles.fact}>{release.quality}</Text>
        <ReleaseSize release={release} />
        <ReleaseTracks release={release} expectedTrackCount={expectedTrackCount} />
        {release.seeders !== null && <ReleasePeers release={release} />}
      </View>
      {release.isUnavailable && <Text style={styles.unavailable}>UNAVAILABLE · SOULSEEK IS DISCONNECTED</Text>}
      {release.rejections.map((rejection) => <Text key={rejection} style={styles.rejection}>{rejection}</Text>)}
      <View style={styles.cardBottom}>
        <View />
        <Button label="Grab" icon="download" onPress={() => onGrab(release)} loading={grabbing} disabled={disabled || release.isUnavailable} />
      </View>
    </View>
  )
}
