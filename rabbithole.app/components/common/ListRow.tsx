import Cover from '@/components/common/Cover'
import Icon, { IconName } from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text, View } from 'react-native'

interface ListRowProps {
  title: string
  meta: string
  coverArtId: string | null
  round?: boolean
  fallbackIcon?: IconName
  isCurrent?: boolean
  onPress: () => void
}

/** A library row: 52px cover, title and a mono meta line */
export default function ListRow({ title, meta, coverArtId, round, fallbackIcon, isCurrent, onPress }: ListRowProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      accessibilityLabel={title}
      style={({ pressed }) => [styles.listRow, pressed && styles.trackRowPressed]}
    >
      <Cover coverArtId={coverArtId} size={52} radius={round ? 26 : 4} fallbackIcon={fallbackIcon} />
      <View style={styles.listRowText}>
        <Text style={[styles.listRowTitle, isCurrent && styles.trackTitleCurrent]} numberOfLines={1}>{title}</Text>
        <Text style={styles.listRowMeta} numberOfLines={1}>{meta}</Text>
      </View>
      <Icon name="chevronRight" size={18} colour={theme.colours.faint} />
    </Pressable>
  )
}
