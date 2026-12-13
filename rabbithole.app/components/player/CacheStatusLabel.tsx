import { useCacheStatus } from '@/hooks/player/useCacheStatus'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Text } from 'react-native'

interface CacheStatusLabelProps {
  songId: string
}

/** DOWNLOADED / CACHED / 64% / STREAM, as on the queue in the design */
export default function CacheStatusLabel({ songId }: CacheStatusLabelProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const status = useCacheStatus(songId)

  if (status === 'downloaded') {
    return <Text style={[styles.cacheStatus, styles.cacheStatusCached]}>DOWNLOADED</Text>
  }

  if (status === 'cached') {
    return <Text style={[styles.cacheStatus, styles.cacheStatusCached]}>CACHED</Text>
  }

  if (status === 'stream') {
    return <Text style={styles.cacheStatus}>STREAM</Text>
  }

  return (
    <Text style={[styles.cacheStatus, styles.cacheStatusDownloading]}>
      {Number.isNaN(status) ? 'CACHING' : `${Math.round(status * 100)}%`}
    </Text>
  )
}
