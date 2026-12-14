import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeRemoteStyles = (theme: Theme) => StyleSheet.create({
  pickerList: {
    gap: 2,
  },
  pickerHint: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.muted,
    paddingHorizontal: 4,
    paddingTop: 8,
  },
  deviceRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    minHeight: 56,
    paddingVertical: 8,
    paddingHorizontal: 4,
  },
  deviceText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  deviceName: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 15,
    color: theme.colours.text,
  },
  deviceNameSelected: {
    color: theme.colours.accent,
  },
  deviceSubtitle: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  playingOn: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
  },
  playingOnLabel: {
    flexShrink: 1,
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    // The icon beside it carries the accent: accent text on the mini player's surface is too faint to read
    color: theme.colours.text,
  },
})
