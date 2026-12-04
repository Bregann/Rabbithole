import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text } from 'react-native'

interface MenuItemProps {
  icon: IconName
  label: string
  onPress: () => void
  destructive?: boolean
}

export default function MenuItem({ icon, label, onPress, destructive }: MenuItemProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const colour = destructive ? theme.colours.accent : theme.colours.text

  return (
    <Pressable onPress={onPress} accessibilityRole="menuitem" style={({ pressed }) => [styles.menuItem, pressed && styles.buttonPressed]}>
      <Icon name={icon} size={20} colour={colour} />
      <Text style={[styles.menuItemLabel, { color: colour }]}>{label}</Text>
    </Pressable>
  )
}
