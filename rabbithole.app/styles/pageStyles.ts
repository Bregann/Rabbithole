import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makePageStyles = (theme: Theme) => StyleSheet.create({
  screen: {
    flex: 1,
    backgroundColor: theme.colours.background,
  },
  page: {
    gap: 40,
  },
  pageCompact: {
    gap: 28,
  },
  section: {
    gap: 18,
  },
  sectionCompact: {
    gap: 12,
  },
  title: {
    fontFamily: theme.fonts.heading,
    fontSize: 44,
    lineHeight: 46,
    letterSpacing: -1.3,
    color: theme.colours.text,
  },
  titleCompact: {
    fontSize: 30,
    lineHeight: 34,
    letterSpacing: -0.9,
  },
  titleRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  titleFlex: {
    flex: 1,
  },
  /** Buttons beside a page title, e.g. Upload and Scan now */
  titleActions: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: 8,
  },
  backRow: {
    flexDirection: 'row',
    alignItems: 'center',
    marginLeft: -10,
    marginBottom: -16,
  },
})
