import Button from '@/components/common/Button'
import AccountBadge from '@/components/layout/AccountBadge'
import { useTheme } from '@/context/themeContext'
import { formatCount } from '@/helpers/ui/formatHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { HomeStatsItem } from '@/interfaces/api/home/GetHomeDto'
import { ShuffleSource } from '@/interfaces/api/enums/ShuffleSource'
import { makeHomeStyles } from '@/styles/homeStyles'
import { Text, View } from 'react-native'

interface HomeHeaderProps {
  greeting: string
  username: string
  stats: HomeStatsItem | undefined
  compact: boolean
  shufflingSource: ShuffleSource | null
  onShuffle: (_source: ShuffleSource) => void
  onOpenAccount: () => void
}

export default function HomeHeader({ greeting, username, stats, compact, shufflingSource, onShuffle, onOpenAccount }: HomeHeaderProps) {
  const styles = useThemedStyles(makeHomeStyles)
  const { theme } = useTheme()

  return (
    <View style={[styles.header, compact && styles.headerCompact]}>
      <View style={[styles.headerText, compact && styles.headerTextCompact]}>
        <View style={styles.greetingRow}>
          <Text style={[styles.greeting, compact && styles.greetingCompact]} accessibilityRole="header">{greeting}</Text>
          {compact && <AccountBadge username={username} size={32} onPress={onOpenAccount} />}
        </View>
        <Text style={[styles.stats, compact && styles.statsCompact]}>
          {stats === undefined ? ' ' : `${formatCount(stats.songCount)} SONGS · ${formatCount(stats.albumCount)} ALBUMS · `}
          {stats !== undefined && (
            <Text style={styles.statsHighlight}>{`${formatCount(stats.newThisWeekCount)} NEW${compact ? '' : ' THIS WEEK'}`}</Text>
          )}
        </Text>
      </View>
      <View style={[styles.shuffleButtons, compact && styles.shuffleButtonsCompact]}>
        <Button
          label="Shuffle library"
          variant="primary"
          icon="shuffle"
          size={compact ? 'large' : 'medium'}
          loading={shufflingSource === 'Library'}
          onPress={() => onShuffle('Library')}
          style={compact && styles.shuffleButtonCompact}
        />
        <Button
          label="Shuffle liked"
          icon="heart"
          iconColour={theme.colours.accent}
          size={compact ? 'large' : 'medium'}
          loading={shufflingSource === 'Liked'}
          onPress={() => onShuffle('Liked')}
          style={compact && styles.shuffleButtonCompact}
        />
      </View>
    </View>
  )
}
