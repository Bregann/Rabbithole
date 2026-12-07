import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeAuthStyles = (theme: Theme) => StyleSheet.create({
  screen: {
    flex: 1,
    backgroundColor: theme.colours.background,
  },
  scroll: {
    flexGrow: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
  },
  card: {
    width: '100%',
    maxWidth: 400,
    gap: 28,
  },
  brand: {
    alignItems: 'center',
    gap: 14,
  },
  wordmark: {
    fontFamily: theme.fonts.heading,
    fontSize: 40,
    letterSpacing: -1.2,
    color: theme.colours.text,
  },
  tagline: {
    fontFamily: theme.fonts.body,
    fontSize: 15,
    color: theme.colours.muted,
    textAlign: 'center',
  },
  form: {
    gap: 16,
  },
  error: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.accent,
  },
  footnote: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
    textAlign: 'center',
  },
  privacyLink: {
    alignSelf: 'center',
    marginTop: -16,
    padding: 4,
  },
  privacyLinkText: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.muted,
    textDecorationLine: 'underline',
  },
})
