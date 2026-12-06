import Logo from '@/components/common/Logo'
import AccountBadge from '@/components/layout/AccountBadge'
import RailButton from '@/components/layout/RailButton'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { NavDestination, navDestinations } from '@/helpers/ui/navigationHelper'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { View } from 'react-native'

interface IconRailProps {
  active: NavDestination | null
  username: string
  onNavigate: (_destination: NavDestination) => void
}

/** The desktop's left-hand navigation */
export default function IconRail({ active, username, onNavigate }: IconRailProps) {
  const styles = useThemedStyles(makeLayoutStyles)

  return (
    <View style={styles.rail} accessibilityRole="menu" accessibilityLabel="Main">
      <View style={styles.railLogo}>
        <Logo size={36} />
      </View>
      {navDestinations.filter((item) => item.onRail).map((item) => (
        <RailButton key={item.id} icon={item.icon} label={item.label} active={active === item.id} onPress={() => onNavigate(item.id)} />
      ))}
      <View style={styles.railSpacer} />
      <RailButton icon="settings" label="Settings" active={active === 'settings'} onPress={() => onNavigate('settings')} />
      <AccountBadge username={username} onPress={() => onNavigate('settings')} />
    </View>
  )
}
