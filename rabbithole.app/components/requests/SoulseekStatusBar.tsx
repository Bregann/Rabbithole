import Button from '@/components/common/Button'
import StatusPill from '@/components/requests/StatusPill'
import { canReconnectSoulseek, soulseekHint, soulseekStateLabel, soulseekStateTone } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SoulseekState } from '@/interfaces/api/enums/SoulseekState'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface SoulseekStatusBarProps {
  state: SoulseekState
  server: string | null
  reconnecting: boolean
  onReconnect: () => void
}

/** slskd's connection to Soulseek, with a Reconnect button while it's down */
export default function SoulseekStatusBar({ state, server, reconnecting, onReconnect }: SoulseekStatusBarProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const down = state === 'Disconnected' || state === 'Unreachable'

  return (
    <View style={[styles.soulseekBar, down && styles.soulseekBarWarning]} accessibilityLabel={`Soulseek ${soulseekStateLabel(state)}`}>
      <View style={styles.soulseekText}>
        <View style={styles.headerRow}>
          <Text style={styles.soulseekTitle}>Soulseek</Text>
          <StatusPill label={soulseekStateLabel(state).toUpperCase()} tone={soulseekStateTone(state)} />
        </View>
        <Text style={styles.soulseekHint}>{state === 'Connected' && server !== null ? `${soulseekHint(state)} Signed in to ${server}.` : soulseekHint(state)}</Text>
      </View>
      {canReconnectSoulseek(state) && <Button label="Reconnect" icon="refresh" onPress={onReconnect} loading={reconnecting} />}
    </View>
  )
}
