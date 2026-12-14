import Chip from '@/components/common/Chip'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { Text, View } from 'react-native'

interface WrapUpHeaderProps {
  title: string
  /** The years with listens, newest first; chips only show when there's more than one */
  years: number[]
  selectedYear: number
  importing: boolean
  compact: boolean
  onSelectYear: (_year: number) => void
}

export default function WrapUpHeader({ title, years, selectedYear, importing, compact, onSelectYear }: WrapUpHeaderProps) {
  const pageStyles = useThemedStyles(makePageStyles)
  const styles = useThemedStyles(makeWrapUpStyles)

  return (
    <View style={styles.header}>
      <Text style={styles.kicker}>YOUR YEAR IN RABBITHOLE</Text>
      <Text style={[pageStyles.title, compact && pageStyles.titleCompact]} accessibilityRole="header">{title}</Text>
      {years.length > 1 && (
        <View style={styles.years} accessibilityRole="toolbar" accessibilityLabel="Year">
          {years.map((year) => (
            <Chip key={year} label={String(year)} active={year === selectedYear} onPress={() => onSelectYear(year)} />
          ))}
        </View>
      )}
      {importing && <Text style={styles.note}>Still bringing in your ListenBrainz history, so this may grow in a few minutes.</Text>}
    </View>
  )
}
