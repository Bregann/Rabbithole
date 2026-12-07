import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makePrivacyStyles = (theme: Theme) => StyleSheet.create({
  content: {
    width: '100%',
    maxWidth: 720,
  },
  updated: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
  },
  section: {
    gap: 10,
  },
  heading: {
    fontFamily: theme.fonts.headingMedium,
    fontSize: 20,
    letterSpacing: -0.4,
    color: theme.colours.text,
  },
  paragraph: {
    fontFamily: theme.fonts.body,
    fontSize: 15,
    lineHeight: 23,
    color: theme.colours.muted,
  },
})
