import Logo from '@/components/common/Logo'
import AccountBadge from '@/components/layout/AccountBadge'
import RailButton from '@/components/layout/RailButton'
import UpdateReadyButton from '@/components/layout/UpdateReadyButton'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { NavDestination, navDestinations } from '@/helpers/ui/navigationHelper'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { View } from 'react-native'

interface IconRailProps {
  active: NavDestination | null
  username: string
  onNavigate: (_destination: NavDestination) => void
  /** The desktop app's update waiting to install, if there is one */
  updateReady?: string | null
  onInstallUpdate?: () => void
}

/** The desktop's left-hand navigation */
export default function IconRail({ active, username, onNavigate, updateReady = null, onInstallUpdate }: IconRailProps) {
  const styles = useThemedStyles(makeLayoutStyles)

  return (
    <View style={styles.rail} role="navigation" accessibilityLabel="Main">
      <View style={styles.railLogo}>
        <Logo size={36} />
      </View>
      {navDestinations.filter((item) => item.onRail).map((item) => (
        <RailButton key={item.id} icon={item.icon} label={item.label} active={active === item.id} onPress={() => onNavigate(item.id)} />
      ))}
      <View style={styles.railSpacer} />
      {updateReady !== null && onInstallUpdate !== undefined && <UpdateReadyButton newVersion={updateReady} onPress={onInstallUpdate} />}
      <RailButton icon="settings" label="Settings" active={active === 'settings'} onPress={() => onNavigate('settings')} />
      <AccountBadge username={username} onPress={() => onNavigate('settings')} />
    </View>
  )
}
