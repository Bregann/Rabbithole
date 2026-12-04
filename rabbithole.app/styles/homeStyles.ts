import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeHomeStyles = (theme: Theme) => StyleSheet.create({
  header: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'flex-end',
    gap: 20,
    paddingBottom: 28,
    borderBottomWidth: 1,
    borderBottomColor: theme.colours.border,
  },
  headerCompact: {
    flexDirection: 'column',
    flexWrap: 'nowrap',
    alignItems: 'stretch',
    gap: 14,
    paddingBottom: 0,
    borderBottomWidth: 0,
  },
  headerText: {
    flexGrow: 1,
    flexBasis: 320,
    minWidth: 0,
    gap: 8,
  },
  headerTextCompact: {
    flexBasis: 'auto',
    gap: 14,
  },
  greetingRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
  },
  greeting: {
    fontFamily: theme.fonts.heading,
    fontSize: 44,
    lineHeight: 46,
    letterSpacing: -1.3,
    color: theme.colours.text,
  },
  greetingCompact: {
    flex: 1,
    fontSize: 26,
    lineHeight: 30,
    letterSpacing: -0.8,
  },
  stats: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },
  statsCompact: {
    fontSize: 11,
  },
  statsHighlight: {
    color: theme.colours.accent,
  },
  shuffleButtons: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
  },
  shuffleButtonsCompact: {
    flexWrap: 'nowrap',
  },
  shuffleButtonCompact: {
    flex: 1,
  },
  onRepeatGrid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    columnGap: 40,
  },
  onRepeatColumn: {
    flexGrow: 1,
    flexBasis: 360,
    minWidth: 0,
  },
})
