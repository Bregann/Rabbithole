import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { NavDestination, navDestinations } from '@/helpers/ui/navigationHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { Pressable, Text, View } from 'react-native'

interface PhoneTabBarProps {
  active: NavDestination | null
  bottomInset: number
  onNavigate: (_destination: NavDestination) => void
}

export default function PhoneTabBar({ active, bottomInset, onNavigate }: PhoneTabBarProps) {
  const styles = useThemedStyles(makeLayoutStyles)
  const { theme } = useTheme()

  return (
    <View style={[styles.tabBar, { paddingBottom: bottomInset }]} accessibilityRole="tablist">
      {navDestinations.filter((item) => item.onTabBar).map((item) => {
        const isActive = active === item.id || (item.id === 'library' && active === 'playlists')

        return (
          <Pressable
            key={item.id}
            style={styles.tab}
            onPress={() => onNavigate(item.id)}
            accessibilityRole="tab"
            accessibilityLabel={item.label}
            accessibilityState={{ selected: isActive }}
          >
            {isActive && <View style={styles.tabIndicator} />}
            <Icon name={item.icon} size={24} colour={isActive ? theme.colours.text : theme.colours.muted} />
            <Text style={[styles.tabLabel, isActive && styles.tabLabelActive]}>{item.label}</Text>
          </Pressable>
        )
      })}
    </View>
  )
}
