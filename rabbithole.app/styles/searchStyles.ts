import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeSearchStyles = (theme: Theme) => StyleSheet.create({
  box: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    height: 52,
    maxWidth: 640,
    paddingLeft: 16,
    paddingRight: 8,
    borderRadius: 26,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    backgroundColor: theme.colours.surface,
  },
  input: {
    flex: 1,
    height: '100%',
    fontFamily: theme.fonts.body,
    fontSize: 16,
    color: theme.colours.text,
    // The web's focus ring would draw a box inside the rounded field; the field is the focus target here
    ...({ outlineStyle: 'none' } as object),
  },
})
