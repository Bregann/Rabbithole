import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeRemoteStyles } from '@/styles/remoteStyles'
import { Text, View } from 'react-native'

interface RemotePlayingOnLabelProps {
  deviceName: string
}

/** "Playing on Living room PC" while controlling another device */
export default function RemotePlayingOnLabel({ deviceName }: RemotePlayingOnLabelProps) {
  const styles = useThemedStyles(makeRemoteStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.playingOn} accessibilityLiveRegion="polite">
      <Icon name="devices" size={14} colour={theme.colours.accent} />
      <Text style={styles.playingOnLabel} numberOfLines={1}>{`PLAYING ON ${deviceName.toUpperCase()}`}</Text>
    </View>
  )
}
