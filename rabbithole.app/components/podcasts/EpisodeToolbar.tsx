import Chip from '@/components/common/Chip'
import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { EpisodeFilter, EpisodeSort, episodeFilters, episodeSortLabels } from '@/helpers/ui/podcastHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { Pressable, Text, View } from 'react-native'

interface EpisodeToolbarProps {
  filter: EpisodeFilter
  sort: EpisodeSort
  onFilterChange: (_filter: EpisodeFilter) => void
  /** Steps to the next sort the podcast offers */
  onSortPress: () => void
}

/** All / Unplayed / Played on the left, the episode sort on the right */
export default function EpisodeToolbar({ filter, sort, onFilterChange, onSortPress }: EpisodeToolbarProps) {
  const styles = useThemedStyles(makePodcastStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.episodeToolbar}>
      <View style={styles.episodeFilters} accessibilityRole="toolbar" accessibilityLabel="Show episodes">
        {episodeFilters.map((item) => (
          <Chip key={item.filter} label={item.label} active={filter === item.filter} onPress={() => onFilterChange(item.filter)} />
        ))}
      </View>
      <Pressable
        onPress={onSortPress}
        style={styles.episodeSortButton}
        accessibilityRole="button"
        accessibilityLabel={`Sorted ${episodeSortLabels[sort].toLowerCase()}. Change sort`}
        hitSlop={8}
      >
        <Text style={common.monoLabel}>{episodeSortLabels[sort]}</Text>
        <Icon name="chevronDown" size={14} colour={theme.colours.muted} />
      </Pressable>
    </View>
  )
}
