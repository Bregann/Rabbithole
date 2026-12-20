import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeDownloadStyles = (theme: Theme) => StyleSheet.create({
  // The download button and its 3/12 count
  button: {
    flexDirection: 'row',
    alignItems: 'center',
  },
  buttonCount: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.accent,
    marginLeft: -4,
    marginRight: 6,
  },

  // A row in Library's downloads
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  rowMain: {
    flex: 1,
    minWidth: 0,
  },

  // "You're offline": above what's downloaded, or in place of a page that needs the server
  offline: {
    gap: 12,
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  offlineText: {
    gap: 2,
  },
  // The buttons sit below the words, never beside them: a row of words and buttons squeezed the words to a sliver on
  // Android instead of wrapping
  offlineActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  offlineTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  offlineMessage: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.subtle,
  },
})
