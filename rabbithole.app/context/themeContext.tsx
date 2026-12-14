import {
  AccentName,
  Theme,
  ThemeName,
  accentLabels,
  buildTheme,
  defaultAccentName,
  defaultThemeName,
  themePalettes,
} from '@/constants/theme'
import { preferenceStorage } from '@/helpers/storage'
import { createContext, useContext, useEffect, useMemo, useState } from 'react'
import { useColorScheme } from 'react-native'

const THEME_KEY = 'rabbithole_theme'
const ACCENT_KEY = 'rabbithole_accent'
const FOLLOW_SYSTEM_KEY = 'rabbithole_follow_system'

export interface ThemeContextType {
  theme: Theme
  themeName: ThemeName
  accentName: AccentName
  followSystem: boolean
  isLoaded: boolean
  setThemeName: (_name: ThemeName) => void
  setAccentName: (_name: AccentName) => void
  setFollowSystem: (_follow: boolean) => void
}

interface ThemeProviderProps {
  children: React.ReactNode
}

/** Exported for Storybook, which provides a fixed theme from its toolbar. The app uses ThemeProvider */
export const ThemeContext = createContext<ThemeContextType | undefined>(undefined)

const isThemeName = (value: string | null): value is ThemeName => value !== null && value in themePalettes
const isAccentName = (value: string | null): value is AccentName => value !== null && value in accentLabels

/**
 * With "follow system" on, a light system scheme shows Light and a dark one shows the chosen theme
 * (or Dark, if the chosen theme is Light).
 */
const resolveThemeName = (chosen: ThemeName, followSystem: boolean, systemScheme: string | null | undefined): ThemeName => {
  if (!followSystem) {
    return chosen
  }

  if (systemScheme === 'light') {
    return 'light'
  }

  return chosen === 'light' ? defaultThemeName : chosen
}

export function ThemeProvider({ children }: ThemeProviderProps) {
  const systemScheme = useColorScheme()
  const [themeName, setThemeNameState] = useState<ThemeName>(defaultThemeName)
  const [accentName, setAccentNameState] = useState<AccentName>(defaultAccentName)
  const [followSystem, setFollowSystemState] = useState(false)
  const [isLoaded, setIsLoaded] = useState(false)

  // Load the device's saved preferences once
  useEffect(() => {
    Promise.all([
      preferenceStorage.getItem(THEME_KEY),
      preferenceStorage.getItem(ACCENT_KEY),
      preferenceStorage.getItem(FOLLOW_SYSTEM_KEY),
    ]).then(([storedTheme, storedAccent, storedFollowSystem]) => {
      if (isThemeName(storedTheme)) {
        setThemeNameState(storedTheme)
      }

      if (isAccentName(storedAccent)) {
        setAccentNameState(storedAccent)
      }

      setFollowSystemState(storedFollowSystem === 'true')
      setIsLoaded(true)
    })
  }, [])

  const value = useMemo<ThemeContextType>(() => ({
    theme: buildTheme(resolveThemeName(themeName, followSystem, systemScheme), accentName),
    themeName,
    accentName,
    followSystem,
    isLoaded,
    setThemeName: (name) => {
      setThemeNameState(name)
      preferenceStorage.setItem(THEME_KEY, name)
    },
    setAccentName: (name) => {
      setAccentNameState(name)
      preferenceStorage.setItem(ACCENT_KEY, name)
    },
    setFollowSystem: (follow) => {
      setFollowSystemState(follow)
      preferenceStorage.setItem(FOLLOW_SYSTEM_KEY, String(follow))
    },
  }), [themeName, accentName, followSystem, isLoaded, systemScheme])

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>
}

export function useTheme(): ThemeContextType {
  const context = useContext(ThemeContext)

  if (!context) {
    throw new Error('useTheme must be used within ThemeProvider')
  }

  return context
}
