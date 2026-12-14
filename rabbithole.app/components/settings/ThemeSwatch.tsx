import { AccentName, ThemeName, themePalettes } from '@/constants/theme'
import { themePreviewColours } from '@/constants/themePreview'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeSettingsStyles } from '@/styles/settingsStyles'
import { Pressable, Text, View } from 'react-native'

interface ThemeSwatchProps {
  name: ThemeName
  accent: AccentName
  selected: boolean
  onPress: () => void
}

/** A tiny picture of the theme: its background, a surface bar and an accent bar */
export default function ThemeSwatch({ name, accent, selected, onPress }: ThemeSwatchProps) {
  const styles = useThemedStyles(makeSettingsStyles)
  const colours = themePreviewColours(name, accent)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="radio"
      // The web drops accessibilityState, so the choice is an aria prop
      aria-checked={selected}
      accessibilityLabel={`${themePalettes[name].label} theme`}
      style={[styles.themeSwatch, selected && styles.swatchSelected]}
    >
      <View style={[styles.themePreview, { backgroundColor: colours.background, borderColor: colours.border }]}>
        <View style={[styles.themePreviewBar, { width: '70%', backgroundColor: colours.text }]} />
        <View style={[styles.themePreviewBar, { width: '45%', backgroundColor: colours.surface }]} />
        <View style={[styles.themePreviewBar, { width: '30%', backgroundColor: colours.accent }]} />
      </View>
      <Text style={styles.swatchLabel}>{themePalettes[name].label}</Text>
    </Pressable>
  )
}
