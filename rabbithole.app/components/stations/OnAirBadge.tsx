import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeStationStyles } from '@/styles/stationStyles'
import { Text, View } from 'react-native'

/** The red light over a studio door: the station playing now */
export default function OnAirBadge() {
  const styles = useThemedStyles(makeStationStyles)

  return (
    <View style={styles.onAir}>
      <Text style={styles.onAirLabel}>ON AIR</Text>
    </View>
  )
}
