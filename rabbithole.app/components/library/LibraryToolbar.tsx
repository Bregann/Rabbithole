import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeLibraryStyles } from '@/styles/libraryStyles'
import { Pressable, Text, View } from 'react-native'

interface LibraryToolbarProps {
  countLabel: string
  sortLabel?: string
  onSortPress?: () => void
}

/** "7 PLAYLISTS" on the left, the album sort on the right */
export default function LibraryToolbar({ countLabel, sortLabel, onSortPress }: LibraryToolbarProps) {
  const styles = useThemedStyles(makeLibraryStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.toolbar}>
      <Text style={common.monoLabel}>{countLabel}</Text>
      {sortLabel !== undefined && onSortPress !== undefined && (
        <Pressable onPress={onSortPress} style={styles.sortButton} accessibilityRole="button" accessibilityLabel={`Sorted by ${sortLabel}. Change sort`} hitSlop={8}>
          <Text style={common.monoLabel}>{sortLabel}</Text>
          <Icon name="chevronDown" size={14} colour={theme.colours.muted} />
        </Pressable>
      )}
    </View>
  )
}
