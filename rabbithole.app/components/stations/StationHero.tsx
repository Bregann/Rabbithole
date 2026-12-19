import Button from '@/components/common/Button'
import OnAirBadge from '@/components/stations/OnAirBadge'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeStationStyles } from '@/styles/stationStyles'
import { Text, View } from 'react-native'

interface StationHeroProps {
  onAir: boolean
  tuning: boolean
  compact: boolean
  onTuneIn: () => void
}

/** Rabbithole Radio, the whole library, at the top of the Radio page */
export default function StationHero({ onAir, tuning, compact, onTuneIn }: StationHeroProps) {
  const styles = useThemedStyles(makeStationStyles)

  return (
    <View style={[styles.hero, compact && styles.heroCompact]}>
      <View style={[styles.heroText, compact && styles.heroTextCompact]}>
        {onAir && <OnAirBadge />}
        <Text style={styles.heroTitle} accessibilityRole="header">Rabbithole Radio</Text>
        <Text style={styles.heroDetail}>
          Your whole library on shuffle, with a host between the songs: what comes up next, what you just heard, and whatever else pops into their head.
        </Text>
      </View>
      <Button
        label={onAir ? 'Tune in again' : 'Tune in'}
        variant="primary"
        icon="radio"
        size="large"
        loading={tuning}
        onPress={onTuneIn}
      />
    </View>
  )
}
