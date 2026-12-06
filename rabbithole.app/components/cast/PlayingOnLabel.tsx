import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCastStyles } from '@/styles/castStyles'
import { Text, View } from 'react-native'

interface PlayingOnLabelProps {
  deviceName: string
  connecting: boolean
}

/** "Playing on Living Room" under the player while casting */
export default function PlayingOnLabel({ deviceName, connecting }: PlayingOnLabelProps) {
  const styles = useThemedStyles(makeCastStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.playingOn} accessibilityLiveRegion="polite">
      <Icon name="cast" size={14} colour={theme.colours.accent} />
      <Text style={styles.playingOnLabel} numberOfLines={1}>
        {`${connecting ? 'CONNECTING TO' : 'PLAYING ON'} ${deviceName.toUpperCase()}`}
      </Text>
    </View>
  )
}
