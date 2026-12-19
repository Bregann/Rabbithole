import Icon from '@/components/common/Icon'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeStationStyles } from '@/styles/stationStyles'
import { Pressable, Text, View } from 'react-native'

interface RadioBannerProps {
  onOpen: () => void
}

/** Home's way in to the radio stations */
export default function RadioBanner({ onOpen }: RadioBannerProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeStationStyles)
  const { theme } = useTheme()

  return (
    <Pressable onPress={onOpen} accessibilityRole="link" style={({ pressed }) => [styles.banner, pressed && commonStyles.buttonPressed]}>
      <Icon name="radio" size={28} colour={theme.colours.accent} />
      <View style={styles.bannerText}>
        <Text style={styles.bannerTitle} numberOfLines={1}>Rabbithole Radio</Text>
        <Text style={styles.bannerDetail} numberOfLines={2}>Tune in to your library, a decade, a genre or a playlist, with a host between the songs</Text>
      </View>
      <Icon name="chevronRight" size={20} colour={theme.colours.muted} />
    </Pressable>
  )
}
