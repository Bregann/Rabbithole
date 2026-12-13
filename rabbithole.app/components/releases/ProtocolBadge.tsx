import { protocolLabel } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseProtocol } from '@/interfaces/api/enums/ReleaseProtocol'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { Text, View } from 'react-native'

interface ProtocolBadgeProps {
  protocol: ReleaseProtocol
}

/** Soulseek is filled with the accent so it stands out in the list; the rest are outlined */
export default function ProtocolBadge({ protocol }: ProtocolBadgeProps) {
  const styles = useThemedStyles(makeReleaseStyles)
  const soulseek = protocol === 'Soulseek'

  return (
    <View style={[styles.protocol, soulseek && styles.protocolSoulseek]}>
      <Text style={[styles.protocolLabel, soulseek && styles.protocolLabelSoulseek]}>{protocolLabel(protocol)}</Text>
    </View>
  )
}
