import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { Pressable, View } from 'react-native'

interface UpdateReadyButtonProps {
  newVersion: string
  onPress: () => void
}

/** On the desktop rail when an update of the desktop app has downloaded: restarts into it */
export default function UpdateReadyButton({ newVersion, onPress }: UpdateReadyButtonProps) {
  const styles = useThemedStyles(makeLayoutStyles)
  const { theme } = useTheme()

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={`Restart to update to version ${newVersion}`}
      style={({ pressed }) => [styles.railButton, styles.railUpdate, pressed && styles.railButtonActive]}
    >
      <Icon name="download" size={22} colour={theme.colours.accent} />
      <View style={styles.railUpdateDot} />
    </Pressable>
  )
}
