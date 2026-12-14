import { ThemeContext, ThemeContextType } from '@/context/themeContext'
import { AccentName, ThemeName, buildTheme } from '@/constants/theme'
import { BricolageGrotesque_600SemiBold, BricolageGrotesque_800ExtraBold } from '@expo-google-fonts/bricolage-grotesque'
import { Inter_400Regular, Inter_500Medium, Inter_600SemiBold } from '@expo-google-fonts/inter'
import { JetBrainsMono_500Medium } from '@expo-google-fonts/jetbrains-mono'
import { useFonts } from 'expo-font'
import { useMemo } from 'react'
import { View, useWindowDimensions } from 'react-native'

interface StoryThemeProps {
  themeName: ThemeName
  accentName: AccentName
  children: React.ReactNode
}

const ignore = () => {}

/** A fixed theme from Storybook's toolbar instead of the device's saved one, on the theme's own background */
export default function StoryTheme({ themeName, accentName, children }: StoryThemeProps) {
  useFonts({
    BricolageGrotesque_600SemiBold,
    BricolageGrotesque_800ExtraBold,
    Inter_400Regular,
    Inter_500Medium,
    Inter_600SemiBold,
    JetBrainsMono_500Medium,
  })

  const { height } = useWindowDimensions()

  const value = useMemo<ThemeContextType>(() => ({
    theme: buildTheme(themeName, accentName),
    themeName,
    accentName,
    followSystem: false,
    isLoaded: true,
    setThemeName: ignore,
    setAccentName: ignore,
    setFollowSystem: ignore,
  }), [themeName, accentName])

  return (
    <ThemeContext.Provider value={value}>
      {/* At least the window's height: the test runner's container is only as tall as its content */}
      <View style={{ flex: 1, minHeight: height, padding: 24, backgroundColor: value.theme.colours.background }}>{children}</View>
    </ThemeContext.Provider>
  )
}
