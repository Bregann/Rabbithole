import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text, View } from 'react-native'

interface SectionHeaderProps {
  /** "01", "02"... in the accent colour, as on the design canvas */
  number?: string
  title: string
  linkLabel?: string
  onLinkPress?: () => void
}

export default function SectionHeader({ number, title, linkLabel, onLinkPress }: SectionHeaderProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { isDesktop } = useResponsive()

  return (
    <View style={styles.sectionHeader}>
      {number !== undefined && <Text style={styles.sectionNumber}>{number}</Text>}
      <Text style={[styles.sectionTitle, !isDesktop && styles.sectionTitleCompact]} numberOfLines={1}>{title}</Text>
      {linkLabel !== undefined && onLinkPress !== undefined && (
        <Pressable onPress={onLinkPress} accessibilityRole="link" hitSlop={8}>
          <Text style={styles.sectionLink}>{linkLabel}</Text>
        </Pressable>
      )}
    </View>
  )
}
