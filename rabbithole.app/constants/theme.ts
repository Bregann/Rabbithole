/**
 * Every colour in the app lives in this file. Themes and accents come from the design canvas linked in docs/BRIEF.md.
 * The accent is picked separately from the theme; Red is the default and each theme tunes its own red for contrast.
 */

export type ThemeName = 'dark' | 'light' | 'midnight' | 'oled' | 'slate'
export type AccentName = 'red' | 'orange' | 'pink' | 'teal' | 'blue' | 'green'

interface ThemePalette {
  label: string
  scheme: 'light' | 'dark'
  background: string
  surface: string
  raised: string
  border: string
  text: string
  muted: string
  red: string
  /** Outlined buttons and the volume track */
  borderStrong: string
  /** Dim mono labels (years, counts, STREAM) */
  subtle: string
  /** Big track numbers */
  faint: string
  /** The buffered part of the seek bar */
  buffered: string
  /** The phone mini player, which floats over the content */
  floating: string
  /** Behind small labels drawn on top of covers */
  overlay: string
  /** Status colours: connected and imported, waiting, failed */
  positive: string
  warning: string
  negative: string
}

export const themePalettes: Record<ThemeName, ThemePalette> = {
  dark: {
    label: 'Dark',
    scheme: 'dark',
    background: '#100E0D',
    surface: '#181514',
    raised: '#221D1B',
    border: '#2B2624',
    text: '#F3EEE9',
    muted: '#A39B95',
    red: '#E8423F',
    borderStrong: '#3A3330',
    subtle: '#8A817C',
    faint: '#6A615C',
    buffered: '#4A423E',
    floating: '#1E1A18',
    overlay: 'rgba(16, 14, 13, 0.8)',
    positive: '#4CC38A',
    warning: '#E8A33D',
    negative: '#F0605D',
  },
  light: {
    label: 'Light',
    scheme: 'light',
    background: '#F6F2EE',
    surface: '#FFFFFF',
    raised: '#E7E0DA',
    border: '#E0D8D2',
    text: '#1A1614',
    muted: '#6B625D',
    red: '#CC2E2B',
    borderStrong: '#CFC6BF',
    subtle: '#857B75',
    faint: '#A59B95',
    buffered: '#CFC6BF',
    floating: '#FFFFFF',
    overlay: 'rgba(246, 242, 238, 0.88)',
    positive: '#1F8A55',
    warning: '#A86400',
    negative: '#C62E2B',
  },
  midnight: {
    label: 'Midnight',
    scheme: 'dark',
    background: '#0B1020',
    surface: '#121A2E',
    raised: '#1A2440',
    border: '#22304F',
    text: '#E8ECF5',
    muted: '#94A1BC',
    red: '#FF5A5F',
    borderStrong: '#2E3D60',
    subtle: '#7A87A3',
    faint: '#5D6985',
    buffered: '#34436A',
    floating: '#16203A',
    overlay: 'rgba(11, 16, 32, 0.8)',
    positive: '#4FD1A0',
    warning: '#F2B04A',
    negative: '#FF6B6F',
  },
  oled: {
    label: 'OLED',
    scheme: 'dark',
    background: '#000000',
    surface: '#0A0A0A',
    raised: '#181818',
    border: '#1F1F1F',
    text: '#F5F5F5',
    muted: '#A0A0A0',
    red: '#E8423F',
    borderStrong: '#2A2A2A',
    subtle: '#808080',
    faint: '#5C5C5C',
    buffered: '#3A3A3A',
    floating: '#111111',
    overlay: 'rgba(0, 0, 0, 0.8)',
    positive: '#4CC38A',
    warning: '#E8A33D',
    negative: '#F0605D',
  },
  slate: {
    label: 'Slate',
    scheme: 'dark',
    background: '#15181C',
    surface: '#1C2026',
    raised: '#262B32',
    border: '#2F353D',
    text: '#E9EDF1',
    muted: '#9AA3AD',
    red: '#E8423F',
    borderStrong: '#3A414A',
    subtle: '#808A95',
    faint: '#626B75',
    buffered: '#444C56',
    floating: '#20252B',
    overlay: 'rgba(21, 24, 28, 0.8)',
    positive: '#4CC38A',
    warning: '#E8A33D',
    negative: '#F0605D',
  },
}

// Red is resolved per theme (ThemePalette.red); the rest are the same everywhere
const fixedAccents: Record<Exclude<AccentName, 'red'>, string> = {
  orange: '#F28C28',
  pink: '#E8508A',
  teal: '#2BB3A3',
  blue: '#3B82F6',
  green: '#3FB950',
}

export const accentLabels: Record<AccentName, string> = {
  red: 'Red',
  orange: 'Orange',
  pink: 'Pink',
  teal: 'Teal',
  blue: 'Blue',
  green: 'Green',
}

/** The logo keeps its own colours whatever the theme */
export const brandColours = {
  rim: '#E8423F',
  wall: '#B02D2B',
  depth: '#5E1614',
  hole: '#100E0D',
  rabbit: '#F3EEE9',
}

export const fonts = {
  heading: 'BricolageGrotesque_800ExtraBold',
  headingMedium: 'BricolageGrotesque_600SemiBold',
  body: 'Inter_400Regular',
  bodyMedium: 'Inter_500Medium',
  bodySemiBold: 'Inter_600SemiBold',
  mono: 'JetBrainsMono_500Medium',
}

export interface Theme {
  name: ThemeName
  accentName: AccentName
  scheme: 'light' | 'dark'
  colours: {
    background: string
    surface: string
    raised: string
    border: string
    text: string
    muted: string
    accent: string
    onAccent: string
    borderStrong: string
    subtle: string
    faint: string
    buffered: string
    floating: string
    overlay: string
    positive: string
    warning: string
    negative: string
  }
  fonts: typeof fonts
}

export const defaultThemeName: ThemeName = 'dark'
export const defaultAccentName: AccentName = 'red'

export const buildTheme = (name: ThemeName, accentName: AccentName): Theme => {
  const palette = themePalettes[name]

  return {
    name,
    accentName,
    scheme: palette.scheme,
    colours: {
      background: palette.background,
      surface: palette.surface,
      raised: palette.raised,
      border: palette.border,
      text: palette.text,
      muted: palette.muted,
      accent: accentName === 'red' ? palette.red : fixedAccents[accentName],
      // Dark text on the accent, as on the design canvas's Shuffle button
      onAccent: '#100E0D',
      borderStrong: palette.borderStrong,
      subtle: palette.subtle,
      faint: palette.faint,
      buffered: palette.buffered,
      floating: palette.floating,
      overlay: palette.overlay,
      positive: palette.positive,
      warning: palette.warning,
      negative: palette.negative,
    },
    fonts,
  }
}
