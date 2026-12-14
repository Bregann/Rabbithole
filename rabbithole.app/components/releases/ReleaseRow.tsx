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

interface ReleaseRowProps {
  release: ReleaseItem
  expectedTrackCount: number | null
  grabbing: boolean
  disabled: boolean
  onGrab: (_release: ReleaseItem) => void
}

/** A row of the desktop release table */
export default function ReleaseRow({ release, expectedTrackCount, grabbing, disabled, onGrab }: ReleaseRowProps) {
  const styles = useThemedStyles(makeReleaseStyles)

  return (
    <View style={styles.row}>
      <View style={styles.colProtocol}>
        <ProtocolBadge protocol={release.protocol} />
      </View>
      <View style={styles.colTitle}>
        <Text style={[styles.releaseTitle, release.isUnavailable && styles.titleUnavailable]} numberOfLines={2}>{release.title}</Text>
        <Text style={styles.releaseIndexer} numberOfLines={1}>
          {release.indexer.toUpperCase()}
          {release.isRecommended && <Text style={styles.recommendedTag}>  ·  RECOMMENDED</Text>}
        </Text>
        {release.isUnavailable && <Text style={styles.unavailable}>UNAVAILABLE · SOULSEEK IS DISCONNECTED</Text>}
        {release.rejections.map((rejection) => <Text key={rejection} style={styles.rejection} numberOfLines={1}>{rejection}</Text>)}
      </View>
      <Text style={[styles.fact, styles.colQuality]} numberOfLines={1}>{release.quality}</Text>
      <View style={styles.colSize}>
        <ReleaseSize release={release} />
      </View>
      <View style={styles.colTracks}>
        <ReleaseTracks release={release} expectedTrackCount={expectedTrackCount} />
      </View>
      <View style={styles.colPeers}>
        <ReleasePeers release={release} />
      </View>
      <Text style={[styles.fact, styles.colAge]}>{formatAge(release.ageHours)}</Text>
      <View style={styles.colAction}>
        <Button label="Grab" icon="download" onPress={() => onGrab(release)} loading={grabbing} disabled={disabled || release.isUnavailable} />
      </View>
    </View>
  )
}
