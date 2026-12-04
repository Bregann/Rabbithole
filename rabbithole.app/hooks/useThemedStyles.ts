import { Theme } from '@/constants/theme'
import { useTheme } from '@/context/themeContext'
import { useMemo } from 'react'

/**
 * Builds a feature's StyleSheet from its factory for the current theme.
 * Factories are module-level constants, so the sheet is only rebuilt when the theme changes.
 */
export function useThemedStyles<T>(factory: (_theme: Theme) => T): T {
  const { theme } = useTheme()
  return useMemo(() => factory(theme), [factory, theme])
}
