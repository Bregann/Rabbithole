import Chip from '@/components/common/Chip'
import { LibraryView, libraryViews } from '@/helpers/ui/libraryHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { View } from 'react-native'

interface LibraryChipsProps {
  view: LibraryView
  onChange: (_view: LibraryView) => void
  /** Podcasts and audiobooks have their own pages; these chips open them */
  onOpenPodcasts: () => void
  onOpenAudiobooks: () => void
}

export default function LibraryChips({ view, onChange, onOpenPodcasts, onOpenAudiobooks }: LibraryChipsProps) {
  const styles = useThemedStyles(makeLibraryStyles)

  return (
    <View style={styles.chips} accessibilityRole="toolbar" accessibilityLabel="Library">
      {libraryViews.map((item) => (
        <Chip key={item.view} label={item.label} active={view === item.view} onPress={() => onChange(item.view)} />
      ))}
      <Chip label="Podcasts" active={false} onPress={onOpenPodcasts} />
      <Chip label="Audiobooks" active={false} onPress={onOpenAudiobooks} />
    </View>
  )
}
