import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeFeedbackStyles = (theme: Theme) => StyleSheet.create({
  content: {
    width: '100%',
    maxWidth: 760,
  },
  intro: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  list: {
    borderBottomWidth: 1,
    borderBottomColor: theme.colours.raised,
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    minHeight: 60,
    paddingVertical: 8,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  rowMain: {
    flex: 1,
    minWidth: 0,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  badge: {
    width: 40,
    height: 40,
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: theme.colours.raised,
  },
  badgeSong: {
    borderRadius: 3,
  },
  badgeArtist: {
    borderRadius: 20,
  },
})
