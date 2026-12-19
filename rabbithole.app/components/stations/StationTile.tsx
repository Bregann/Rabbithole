import Cover from '@/components/common/Cover'
import Icon from '@/components/common/Icon'
import OnAirBadge from '@/components/stations/OnAirBadge'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeStationStyles } from '@/styles/stationStyles'
import { ActivityIndicator, Pressable, Text, View } from 'react-native'

interface StationTileProps {
  name: string
  /** What's on it: "1,240 SONGS", "1990 to 1999" */
  detail: string
  /** A playlist's or decade's cover; a radio icon when there's none */
  coverArtId?: string | null
  onAir: boolean
  tuning: boolean
  onPress: () => void
}

/** One station on the Radio page: a decade, a genre or a playlist. Pressing it tunes in */
export default function StationTile({ name, detail, coverArtId, onAir, tuning, onPress }: StationTileProps) {
  const styles = useThemedStyles(makeStationStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <Pressable
      onPress={onPress}
      disabled={tuning}
      accessibilityRole="button"
      accessibilityHint="Tunes in to this station"
      aria-busy={tuning}
      style={({ pressed }) => [styles.tile, onAir && styles.tileOnAir, pressed && common.buttonPressed]}
    >
      <View style={styles.tileTop}>
        {coverArtId !== undefined && coverArtId !== null
          ? <Cover coverArtId={coverArtId} size={40} requestSize={100} radius={4} />
          : <Icon name="radio" size={22} colour={onAir ? theme.colours.accent : theme.colours.muted} />}
        {tuning && <ActivityIndicator size="small" color={theme.colours.accent} accessibilityLabel={`Tuning in to ${name}`} />}
        {!tuning && onAir && <OnAirBadge />}
      </View>
      <View>
        <Text style={styles.tileName} numberOfLines={2}>{name}</Text>
        <Text style={styles.tileDetail} numberOfLines={1}>{detail}</Text>
      </View>
    </Pressable>
  )
}
