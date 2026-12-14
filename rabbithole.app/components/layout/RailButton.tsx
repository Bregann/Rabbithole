import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { Pressable } from 'react-native'

interface RailButtonProps {
  icon: IconName
  label: string
  active: boolean
  onPress: () => void
}

export default function RailButton({ icon, label, active, onPress }: RailButtonProps) {
  const styles = useThemedStyles(makeLayoutStyles)
  const { theme } = useTheme()

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      accessibilityLabel={label}
      // The page you're on, as a web page marks it in its navigation
      aria-current={active ? 'page' : undefined}
      style={({ pressed }) => [styles.railButton, (active || pressed) && styles.railButtonActive]}
    >
      <Icon name={icon} size={22} colour={active ? theme.colours.text : theme.colours.muted} />
    </Pressable>
  )
}
