import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeLyricsStyles = (theme: Theme) => StyleSheet.create({
  panel: {
    alignSelf: 'stretch',
    paddingHorizontal: 8,
  },
  scroll: {
    flex: 1,
  },
  content: {
    gap: 14,
  },
  line: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 22,
    lineHeight: 30,
    letterSpacing: -0.3,
    color: theme.colours.faint,
  },
  lineLarge: {
    fontSize: 26,
    lineHeight: 34,
  },
  linePast: {
    color: theme.colours.subtle,
  },
  lineActive: {
    color: theme.colours.text,
  },
  linePlain: {
    color: theme.colours.text,
  },
  gap: {
    height: 8,
  },
  footer: {
    paddingTop: 8,
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
  },
  message: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 10,
  },
  messageTitle: {
    fontFamily: theme.fonts.headingMedium,
    fontSize: 20,
    color: theme.colours.text,
  },
  messageText: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    color: theme.colours.muted,
    textAlign: 'center',
  },
})
