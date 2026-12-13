import { peersLabel } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text } from 'react-native'

interface ReleasePeersProps {
  release: ReleaseItem
}

/** Seeders and peers for torrents; a dash for Soulseek and Usenet */
export default function ReleasePeers({ release }: ReleasePeersProps) {
  const styles = useThemedStyles(makeReleaseStyles)

  return <Text style={[styles.fact, release.seeders === 0 && styles.factBad]}>{peersLabel(release) ?? '—'}</Text>
}
