import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text } from 'react-native'

interface MenuItemProps {
  icon: IconName
  label: string
  onPress: () => void
  destructive?: boolean
  /** Tighter rows with a hover highlight, for the desktop right-click menu */
  compact?: boolean
}

export default function MenuItem({ icon, label, onPress, destructive, compact }: MenuItemProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const colour = destructive ? theme.colours.accent : theme.colours.text

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="menuitem"
      style={({ pressed, hovered }) => [
        styles.menuItem,
        compact && styles.menuItemCompact,
        compact && hovered && styles.menuItemHovered,
        pressed && styles.buttonPressed,
      ]}
    >
      <Icon name={icon} size={compact ? 18 : 20} colour={colour} />
      <Text style={[styles.menuItemLabel, compact && styles.menuItemLabelCompact, { color: colour }]}>{label}</Text>
    </Pressable>
  )
}
