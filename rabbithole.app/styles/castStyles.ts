import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeCastStyles = (theme: Theme) => StyleSheet.create({
  pickerList: {
    gap: 2,
  },
  option: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    minHeight: 56,
    paddingHorizontal: 4,
    paddingVertical: 6,
  },
  optionText: {
    flex: 1,
    gap: 2,
  },
  optionName: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 15,
    color: theme.colours.text,
  },
  optionDetail: {
    fontFamily: theme.fonts.body,
    fontSize: 12,
    color: theme.colours.muted,
  },
  pickerSearching: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    textTransform: 'uppercase',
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
