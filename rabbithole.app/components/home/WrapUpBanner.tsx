import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeWrapUpStyles } from '@/styles/wrapUpStyles'
import { Pressable, Text, View } from 'react-native'

interface WrapUpBannerProps {
  year: number
  /** False through December, while the year is still going */
  isFinished: boolean
  onOpen: () => void
}

/** Home's way in to the wrap-up in December and January */
export default function WrapUpBanner({ year, isFinished, onOpen }: WrapUpBannerProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeWrapUpStyles)
  const { theme } = useTheme()
  const title = isFinished ? `Your ${year} in Rabbithole` : `Your ${year} so far`

  return (
    <Pressable onPress={onOpen} accessibilityRole="link" accessibilityLabel={title} style={({ pressed }) => [styles.banner, pressed && commonStyles.buttonPressed]}>
      <Text style={styles.bannerYear}>{year}</Text>
      <View style={styles.bannerText}>
        <Text style={styles.bannerTitle} numberOfLines={1}>{title}</Text>
        <Text style={styles.bannerDetail} numberOfLines={2}>Your top songs, artists and albums, and when you listened most</Text>
      </View>
      <Icon name="chevronRight" size={20} colour={theme.colours.muted} />
    </Pressable>
  )
}
