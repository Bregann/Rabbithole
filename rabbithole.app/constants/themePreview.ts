import { AccentName, ThemeName, buildTheme } from '@/constants/theme'

/** The colours a theme swatch shows, taken from the theme itself so no colour is written outside theme.ts */
export const themePreviewColours = (name: ThemeName, accent: AccentName) => {
  const preview = buildTheme(name, accent)
  return {
    background: preview.colours.background,
    surface: preview.colours.raised,
    border: preview.colours.border,
    text: preview.colours.text,
    accent: preview.colours.accent,
  }
}

export const accentColour = (themeName: ThemeName, accent: AccentName): string => buildTheme(themeName, accent).colours.accent
