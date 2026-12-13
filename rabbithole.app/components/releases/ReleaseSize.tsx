import { formatBytes } from '@/helpers/ui/formatHelper'
import { sizeVerdictLabel } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text } from 'react-native'

interface ReleaseSizeProps {
  release: ReleaseItem
}

/** "350 MB · 905 KBPS", with a warning when the size doesn't fit the format */
export default function ReleaseSize({ release }: ReleaseSizeProps) {
  const styles = useThemedStyles(makeReleaseStyles)
  const verdict = sizeVerdictLabel(release.sizeVerdict)

  return (
    <>
      <Text style={styles.fact}>{`${formatBytes(release.sizeBytes, 2)}${release.kbps !== null ? ` · ${release.kbps} KBPS` : ''}`}</Text>
      {verdict !== null && <Text style={[styles.fact, styles.factBad]}>{verdict.toUpperCase()}</Text>}
    </>
  )
}
