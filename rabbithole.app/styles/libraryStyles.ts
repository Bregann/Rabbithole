import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeLibraryStyles = (theme: Theme) => StyleSheet.create({
  // Album / artist / playlist header
  collectionHeader: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 28,
  },
  collectionHeaderCompact: {
    flexDirection: 'column',
    alignItems: 'center',
    gap: 18,
  },
  collectionText: {
    flex: 1,
    minWidth: 0,
    gap: 10,
  },
  collectionTextCompact: {
    flex: 0,
    alignSelf: 'stretch',
    alignItems: 'center',
  },
  kicker: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.accent,
  },
  collectionTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 48,
    lineHeight: 50,
    letterSpacing: -1.5,
    color: theme.colours.text,
  },
  collectionTitleCompact: {
    fontSize: 28,
    lineHeight: 32,
    letterSpacing: -0.8,
    textAlign: 'center',
  },
  collectionSubtitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  collectionMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },
  collectionActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 10,
    paddingTop: 6,
  },
  collectionActionsCompact: {
    justifyContent: 'center',
  },

  // Library page
  chips: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  toolbar: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    minHeight: 32,
  },
  sortButton: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  loadMore: {
    alignItems: 'center',
    paddingTop: 12,
  },
})
