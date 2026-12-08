import { formatCount } from '@/helpers/ui/formatHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { Text, View } from 'react-native'

interface WrapUpHeadlineProps {
  minutes: number
  songCount: number
  artistCount: number
  albumCount: number
  daysListened: number
  compact: boolean
}

/** The minutes listened as the page's one big number, with the other counts beside it */
export default function WrapUpHeadline({ minutes, songCount, artistCount, albumCount, daysListened, compact }: WrapUpHeadlineProps) {
  const styles = useThemedStyles(makeWrapUpStyles)
  const stats = [
    { label: 'SONGS', value: songCount },
    { label: 'ARTISTS', value: artistCount },
    { label: 'ALBUMS', value: albumCount },
    { label: 'DAYS', value: daysListened },
  ]

  return (
    <View style={[styles.headline, compact && styles.headlineCompact]}>
      <View style={styles.hero}>
        <Text style={[styles.heroValue, compact && styles.heroValueCompact]}>{formatCount(minutes)}</Text>
        <Text style={styles.statLabel}>MINUTES LISTENED</Text>
      </View>
      <View style={[styles.statRow, compact && styles.statRowCompact]}>
        {stats.map((stat) => (
          <View key={stat.label} style={styles.stat}>
            <Text style={[styles.statValue, compact && styles.statValueCompact]}>{formatCount(stat.value)}</Text>
            <Text style={styles.statLabel}>{stat.label}</Text>
          </View>
        ))}
      </View>
    </View>
  )
}
