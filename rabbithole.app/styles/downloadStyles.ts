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
})
