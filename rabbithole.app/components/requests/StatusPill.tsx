import { useTheme } from '@/context/themeContext'
import { StatusTone } from '@/helpers/ui/requestHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeRequestStyles, toneColour } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface StatusPillProps {
  label: string
  tone: StatusTone
}

/** A coloured dot and a mono label: request statuses and Soulseek's connection */
export default function StatusPill({ label, tone }: StatusPillProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { theme } = useTheme()
  const colour = toneColour(theme, tone)

  return (
    <View style={styles.pill}>
      <View style={[styles.pillDot, { backgroundColor: colour }]} />
      <Text style={[styles.pillLabel, { color: colour }]} numberOfLines={1}>{label}</Text>
    </View>
  )
}
