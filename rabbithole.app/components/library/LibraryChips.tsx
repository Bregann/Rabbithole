import Chip from '@/components/common/Chip'
import { LibraryView, libraryViews } from '@/helpers/ui/libraryHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { View } from 'react-native'

interface LibraryChipsProps {
  view: LibraryView
  onChange: (_view: LibraryView) => void
}

export default function LibraryChips({ view, onChange }: LibraryChipsProps) {
  const styles = useThemedStyles(makeLibraryStyles)

  return (
    <View style={styles.chips} accessibilityRole="tablist">
      {libraryViews.map((item) => (
        <Chip key={item.view} label={item.label} active={view === item.view} onPress={() => onChange(item.view)} />
      ))}
    </View>
  )
}
