import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { Text, View } from 'react-native'

interface WrapUpMomentProps {
  label: string
  value: string
  detail: string
}

export default function WrapUpMoment({ label, value, detail }: WrapUpMomentProps) {
  const styles = useThemedStyles(makeWrapUpStyles)

  return (
    <View style={styles.moment}>
      <Text style={styles.statLabel}>{label}</Text>
      <Text style={styles.momentValue}>{value}</Text>
      <Text style={styles.momentDetail}>{detail}</Text>
    </View>
  )
}
