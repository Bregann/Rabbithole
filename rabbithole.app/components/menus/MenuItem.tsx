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
  /** Marks the chosen option with a tick, e.g. the device that's playing */
  selected?: boolean
}

export default function MenuItem({ icon, label, onPress, destructive, compact, selected }: MenuItemProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const colour = destructive || selected ? theme.colours.accent : theme.colours.text

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="menuitem"
      accessibilityState={selected !== undefined ? { selected } : undefined}
      style={({ pressed, hovered }) => [
        styles.menuItem,
        compact && styles.menuItemCompact,
        compact && hovered && styles.menuItemHovered,
        pressed && styles.buttonPressed,
      ]}
    >
      <Icon name={icon} size={compact ? 18 : 20} colour={colour} />
      <Text style={[styles.menuItemLabel, compact && styles.menuItemLabelCompact, { color: colour }]} numberOfLines={1}>{label}</Text>
      {selected && <Icon name="check" size={compact ? 16 : 18} colour={colour} />}
    </Pressable>
  )
}
