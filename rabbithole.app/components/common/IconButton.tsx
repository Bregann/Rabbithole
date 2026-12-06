import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, StyleProp, ViewStyle } from 'react-native'

interface IconButtonProps {
  icon: IconName
  label: string
  onPress: () => void
  /** The tap target; the icon is drawn at iconSize inside it */
  size?: number
  iconSize?: number
  colour?: string
  /** 'solid' is the round play button: text-coloured disc with a background-coloured icon */
  variant?: 'plain' | 'solid' | 'raised'
  disabled?: boolean
  style?: StyleProp<ViewStyle>
}

export default function IconButton({ icon, label, onPress, size = 40, iconSize = 20, colour, variant = 'plain', disabled, style }: IconButtonProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const iconColour = colour ?? (variant === 'solid' ? theme.colours.background : theme.colours.text)

  return (
    <Pressable
      onPress={onPress}
      disabled={disabled}
      accessibilityRole="button"
      accessibilityLabel={label}
      hitSlop={4}
      style={({ pressed }) => [
        styles.iconButton,
        { width: size, height: size, borderRadius: size / 2 },
        variant === 'solid' && styles.iconButtonSolid,
        variant === 'raised' && styles.iconButtonRaised,
        pressed && styles.buttonPressed,
        disabled && styles.buttonDisabled,
        style,
      ]}
    >
      <Icon name={icon} size={iconSize} colour={iconColour} />
    </Pressable>
  )
}
