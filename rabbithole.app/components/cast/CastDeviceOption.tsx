import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCastStyles } from '@/styles/castStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text, View } from 'react-native'

interface CastDeviceOptionProps {
  icon: IconName
  name: string
  /** What it is, e.g. "Chromecast · Google Nest Mini", or "Connecting…" */
  detail: string
  selected: boolean
  onPress: () => void
}

/** One choice in "Play on": a radio button, so put it in a radio group */
export default function CastDeviceOption({ icon, name, detail, selected, onPress }: CastDeviceOptionProps) {
  const common = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeCastStyles)
  const { theme } = useTheme()
  const colour = selected ? theme.colours.accent : theme.colours.text

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="radio"
      // Both lines, as a screen reader would read them out
      accessibilityLabel={`${name}, ${detail}`}
      aria-checked={selected}
      style={({ pressed }) => [styles.option, pressed && common.buttonPressed]}
    >
      <Icon name={icon} size={20} colour={colour} />
      <View style={styles.optionText}>
        <Text style={styles.optionName} numberOfLines={1}>{name}</Text>
        <Text style={styles.optionDetail} numberOfLines={1}>{detail}</Text>
      </View>
      {selected && <Icon name="check" size={18} colour={colour} />}
    </Pressable>
  )
}
