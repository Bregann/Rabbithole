import Chip from '@/components/common/Chip'
import CoverCollage from '@/components/library/CoverCollage'
import { decadeLabel, decadeMeta } from '@/helpers/ui/yearsHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { YearsDecadeItem } from '@/interfaces/api/library/GetYearsDto'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { Pressable, Text, View } from 'react-native'

interface DecadeRowProps {
  decade: YearsDecadeItem
  compact: boolean
  onOpenDecade: () => void
  onOpenYear: (_year: number) => void
}

/** One decade in the Years view: its covers and name open the decade, its year chips open a single year */
export default function DecadeRow({ decade, compact, onOpenDecade, onOpenYear }: DecadeRowProps) {
  const styles = useThemedStyles(makeLibraryStyles)
  const common = useThemedStyles(makeCommonStyles)
  const label = decadeLabel(decade.decade)
  const meta = decadeMeta(decade)

  return (
    <View style={styles.decadeRow}>
      <Pressable
        onPress={onOpenDecade}
        accessibilityRole="link"
        accessibilityLabel={`The ${label}, ${meta.toLowerCase()}`}
        style={({ pressed }) => pressed && common.buttonPressed}
      >
        <CoverCollage coverArtIds={decade.coverArtIds} size={compact ? 84 : 112} />
      </Pressable>
      <View style={styles.decadeText}>
        <Pressable onPress={onOpenDecade} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">
          <Text style={styles.decadeTitle}>{label}</Text>
          <Text style={styles.decadeMeta}>{meta}</Text>
        </Pressable>
        <View style={styles.yearChips}>
          {decade.years.map((year) => (
            <Chip key={year.year} label={String(year.year)} active={false} onPress={() => onOpenYear(year.year)} />
          ))}
        </View>
      </View>
    </View>
  )
}
