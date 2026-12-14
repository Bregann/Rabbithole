import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text } from 'react-native'

interface ChipProps {
  label: string
  active: boolean
  onPress: () => void
}

export default function Chip({ label, active, onPress }: ChipProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      // accessibilityState for Android; React Native Web only reads the aria props
      accessibilityState={{ selected: active }}
      aria-pressed={active}
      style={({ pressed }) => [styles.chip, active && styles.chipActive, pressed && styles.buttonPressed]}
    >
      <Text style={[styles.chipLabel, active && styles.chipLabelActive]}>{label}</Text>
    </Pressable>
  )
}
