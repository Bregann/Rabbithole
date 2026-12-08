import Icon from '@/components/common/Icon'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { notForMeSubtitle } from '@/helpers/ui/feedbackHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { NotForMeItem } from '@/interfaces/api/feedback/GetBlockedDto'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeFeedbackStyles } from '@/styles/feedbackStyles'
import { Pressable, Text, View } from 'react-native'

interface NotForMeRowProps {
  item: NotForMeItem
  /** Artists open their page; songs have none of their own */
  onOpen: (() => void) | null
  onRemove: () => void
}

/** One song or artist in the Not for me list, with a button to take it off */
export default function NotForMeRow({ item, onOpen, onRemove }: NotForMeRowProps) {
  const styles = useThemedStyles(makeFeedbackStyles)
  const commonStyles = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()
  const isArtist = item.kind === 'Artist'

  const main = (
    <>
      <View style={[styles.badge, isArtist ? styles.badgeArtist : styles.badgeSong]}>
        <Icon name={isArtist ? 'person' : 'disc'} size={18} colour={theme.colours.muted} />
      </View>
      <View style={commonStyles.trackText}>
        <Text style={commonStyles.trackTitle} numberOfLines={1}>{item.name}</Text>
        <Text style={commonStyles.trackArtist} numberOfLines={1}>{notForMeSubtitle(item)}</Text>
      </View>
    </>
  )

  return (
    <View style={styles.row}>
      {onOpen !== null
        ? <Pressable style={styles.rowMain} onPress={onOpen} accessibilityRole="link" accessibilityLabel={`Go to ${item.name}`}>{main}</Pressable>
        : <View style={styles.rowMain}>{main}</View>}
      <IconButton icon="close" label={`Take ${item.name} off Not for me`} onPress={onRemove} />
    </View>
  )
}
