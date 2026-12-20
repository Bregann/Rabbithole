import Button from '@/components/common/Button'
import OnAirBadge from '@/components/stations/OnAirBadge'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeStationStyles } from '@/styles/stationStyles'
import { Text, View } from 'react-native'

interface OnAirBarProps {
  stationName: string
  onStop: () => void
}

/** The station playing now, at the top of the Radio page, with a way to tune out */
export default function OnAirBar({ stationName, onStop }: OnAirBarProps) {
  const styles = useThemedStyles(makeStationStyles)

  return (
    <View style={styles.onAirBar}>
      <OnAirBadge />
      <Text style={styles.onAirName} numberOfLines={1}>{stationName}</Text>
      <Button label="Stop" icon="stop" onPress={onStop} />
    </View>
  )
}
