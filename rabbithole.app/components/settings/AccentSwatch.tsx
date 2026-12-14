import Icon from '@/components/common/Icon'
import { AccentName, ThemeName, accentLabels } from '@/constants/theme'
import { accentColour } from '@/constants/themePreview'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSettingsStyles } from '@/styles/settingsStyles'
import { Pressable, View } from 'react-native'

interface AccentSwatchProps {
  accent: AccentName
  themeName: ThemeName
  selected: boolean
  onPress: () => void
}

export default function AccentSwatch({ accent, themeName, selected, onPress }: AccentSwatchProps) {
  const styles = useThemedStyles(makeSettingsStyles)
  const { theme } = useTheme()
  const colour = accentColour(themeName, accent)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="radio"
      // The web drops accessibilityState, so the choice is an aria prop
      aria-checked={selected}
      accessibilityLabel={`${accentLabels[accent]} accent`}
      style={[styles.accentSwatch, selected && { borderColor: colour }]}
    >
      <View style={[styles.accentDot, { backgroundColor: colour }]}>
        {selected && <Icon name="check" size={18} colour={theme.colours.onAccent} />}
      </View>
    </Pressable>
  )
}
