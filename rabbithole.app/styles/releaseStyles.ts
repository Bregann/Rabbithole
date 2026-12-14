import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeReleaseStyles = (theme: Theme) => StyleSheet.create({
  // Header
  header: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 20,
  },
  headerCompact: {
    gap: 14,
  },
  headerText: {
    flex: 1,
    minWidth: 0,
    gap: 6,
  },
  kicker: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1.2,
    color: theme.colours.accent,
  },
  title: {
    fontFamily: theme.fonts.heading,
    fontSize: 34,
    lineHeight: 38,
    letterSpacing: -0.8,
    color: theme.colours.text,
  },
  titleCompact: {
    fontSize: 24,
    lineHeight: 28,
  },
  searchAgain: {
    alignSelf: 'flex-start',
    marginTop: 6,
  },
  meta: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.6,
    color: theme.colours.muted,
  },

  // Recommended card
  recommended: {
    gap: 12,
    padding: 18,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.accent,
    backgroundColor: theme.colours.surface,
  },
  recommendedTop: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: 10,
  },
  recommendedLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1.2,
    color: theme.colours.accent,
  },
  recommendedTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  recommendedReasons: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  recommendedFacts: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 14,
  },
  recommendedActions: {
    flexDirection: 'row',
    gap: 10,
  },

  // Protocol badge
  protocol: {
    paddingHorizontal: 7,
    paddingVertical: 3,
    borderRadius: 4,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
  },
  protocolSoulseek: {
    borderColor: theme.colours.accent,
    backgroundColor: theme.colours.accent,
  },
  protocolLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.8,
    color: theme.colours.muted,
  },
  protocolLabelSoulseek: {
    color: theme.colours.onAccent,
  },

  // Table (desktop) and cards (phone)
  table: {
    borderBottomWidth: 1,
    borderBottomColor: theme.colours.raised,
  },
  tableHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingBottom: 8,
  },
  headerCell: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 1,
    // Faint is too dim for text this small
    color: theme.colours.subtle,
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 12,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  // An unavailable release mutes its title rather than fading the whole row, which left its small text too faint to read
  titleUnavailable: {
    color: theme.colours.muted,
  },
  card: {
    gap: 8,
    paddingVertical: 14,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  cardTop: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  cardFacts: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  cardBottom: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 10,
  },
  colProtocol: {
    width: 86,
  },
  colTitle: {
    flex: 1,
    minWidth: 0,
    gap: 3,
  },
  colQuality: {
    width: 96,
  },
  colSize: {
    width: 110,
    gap: 2,
  },
  colTracks: {
    width: 100,
  },
  colPeers: {
    width: 120,
  },
  colAge: {
    width: 44,
  },
  colAction: {
    width: 92,
    alignItems: 'flex-end',
  },
  releaseTitle: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 13.5,
    color: theme.colours.text,
  },
  releaseIndexer: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    color: theme.colours.subtle,
  },
  fact: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },
  factGood: {
    color: theme.colours.positive,
  },
  factBad: {
    color: theme.colours.warning,
  },
  rejection: {
    fontFamily: theme.fonts.body,
    fontSize: 12,
    color: theme.colours.negative,
  },
  unavailable: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 0.6,
    color: theme.colours.negative,
  },
  recommendedTag: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.8,
    color: theme.colours.accent,
  },
})
