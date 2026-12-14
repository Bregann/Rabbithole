import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeRemoteStyles } from '@/styles/remoteStyles'
import { Pressable, Text, View } from 'react-native'

interface RemoteDeviceRowProps {
  icon: IconName
  name: string
  subtitle: string
  /** The device in charge: playing, or being controlled */
  selected: boolean
  onPress: () => void
}

/** One device in the "Your devices" list: its name and what it's playing */
export default function RemoteDeviceRow({ icon, name, subtitle, selected, onPress }: RemoteDeviceRowProps) {
  const styles = useThemedStyles(makeRemoteStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const colour = selected ? theme.colours.accent : theme.colours.text

  return (
    <Pressable
      onPress={onPress}
      // One choice of several, in the picker's radio group; named by its name and what it's playing
      accessibilityRole="radio"
      aria-checked={selected}
      style={({ pressed }) => [styles.deviceRow, pressed && common.buttonPressed]}
    >
      <Icon name={icon} size={22} colour={colour} />
      <View style={styles.deviceText}>
        <Text style={[styles.deviceName, selected && styles.deviceNameSelected]} numberOfLines={1}>{name}</Text>
        <Text style={styles.deviceSubtitle} numberOfLines={1}>{subtitle}</Text>
      </View>
      {selected && <Icon name="check" size={18} colour={colour} />}
    </Pressable>
  )
}
