import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeCastStyles = (theme: Theme) => StyleSheet.create({
  pickerList: {
    gap: 2,
  },
  pickerSearching: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.muted,
    paddingHorizontal: 4,
    paddingTop: 8,
  },
  playingOn: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 6,
  },
  playingOnLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    // The icon beside it carries the accent: accent text on the mini player's surface is too faint to read
    color: theme.colours.text,
  },
})
