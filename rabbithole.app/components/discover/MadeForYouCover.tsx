import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { StyleProp, Text, View, ViewStyle } from 'react-native'
import Svg, { Circle } from 'react-native-svg'

interface MadeForYouCoverProps {
  /** The short word in the corner, e.g. EXPLORE */
  label: string
  /** Moves the hole so each kind of playlist looks different */
  variant: number
  /** Drawn size; omit to fill the parent's width (square) */
  size?: number
  style?: StyleProp<ViewStyle>
}

// Where the hole sits for each variant, in a 100 × 100 box
const holes = [
  { x: 68, y: 70 },
  { x: 30, y: 72 },
  { x: 70, y: 34 },
  { x: 50, y: 62 },
]

/** ListenBrainz playlists have no cover art, so they get the logo's rings sinking into a hole in the accent colour */
export default function MadeForYouCover({ label, variant, size, style }: MadeForYouCoverProps) {
  const styles = useThemedStyles(makeDiscoverStyles)
  const { theme } = useTheme()
  const hole = holes[variant % holes.length]
  const dimensions = size !== undefined ? { width: size, height: size } : undefined

  return (
    // Decorative: the tile around it is named by the playlist's title
    <View style={[styles.madeForYouCover, dimensions, style]} aria-hidden>
      <Svg width="100%" height="100%" viewBox="0 0 100 100">
        <Circle cx={hole.x} cy={hole.y} r={58} fill="none" stroke={theme.colours.accent} strokeWidth={1.5} strokeOpacity={0.25} />
        <Circle cx={hole.x + 2} cy={hole.y + 2} r={44} fill="none" stroke={theme.colours.accent} strokeWidth={2} strokeOpacity={0.45} />
        <Circle cx={hole.x + 4} cy={hole.y + 4} r={30} fill="none" stroke={theme.colours.accent} strokeWidth={2.5} strokeOpacity={0.75} />
        <Circle cx={hole.x + 6} cy={hole.y + 6} r={17} fill={theme.colours.background} stroke={theme.colours.accent} strokeWidth={3} />
      </Svg>
      <Text style={styles.madeForYouCoverLabel}>{label}</Text>
    </View>
  )
}
