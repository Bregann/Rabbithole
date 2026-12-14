import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ActivityIndicator, Pressable, StyleProp, Text, ViewStyle } from 'react-native'

interface ButtonProps {
  label: string
  onPress: () => void
  variant?: 'primary' | 'outline'
  size?: 'medium' | 'large'
  icon?: IconName
  /** Defaults to the label colour */
  iconColour?: string
  disabled?: boolean
  loading?: boolean
  style?: StyleProp<ViewStyle>
}

export default function Button({ label, onPress, variant = 'outline', size = 'medium', icon, iconColour, disabled, loading, style }: ButtonProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const isPrimary = variant === 'primary'
  const labelColour = isPrimary ? theme.colours.onAccent : theme.colours.text

  return (
    <Pressable
      onPress={onPress}
      disabled={disabled || loading}
      accessibilityRole="button"
      style={({ pressed }) => [
        styles.button,
        size === 'large' && styles.buttonLarge,
        isPrimary ? styles.buttonPrimary : styles.buttonOutline,
        pressed && styles.buttonPressed,
        (disabled || loading) && styles.buttonDisabled,
        style,
      ]}
    >
      {loading ? <ActivityIndicator size="small" color={labelColour} accessibilityLabel={`${label}, loading`} /> : icon && <Icon name={icon} size={16} colour={iconColour ?? labelColour} />}
      <Text style={[styles.buttonLabel, isPrimary && styles.buttonLabelPrimary]}>{label}</Text>
    </Pressable>
  )
}
