import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeWrapUpStyles = (theme: Theme) => StyleSheet.create({
  // Header
  header: {
    gap: 10,
  },
  kicker: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1.2,
    color: theme.colours.subtle,
  },
  years: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  note: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },

  // The headline number and the counts beside it
  headline: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'flex-end',
    gap: 32,
    paddingVertical: 24,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderBottomWidth: StyleSheet.hairlineWidth,
    borderColor: theme.colours.border,
  },
  headlineCompact: {
    gap: 20,
    paddingVertical: 18,
  },
  hero: {
    gap: 2,
  },
  heroValue: {
    fontFamily: theme.fonts.heading,
    fontSize: 72,
    lineHeight: 76,
    letterSpacing: -2.4,
    color: theme.colours.accent,
  },
  heroValueCompact: {
    fontSize: 52,
    lineHeight: 56,
    letterSpacing: -1.6,
  },
  statRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 28,
    paddingBottom: 8,
  },
  statRowCompact: {
    gap: 20,
    paddingBottom: 0,
  },
  stat: {
    gap: 2,
  },
  statValue: {
    fontFamily: theme.fonts.headingMedium,
    fontSize: 26,
    lineHeight: 30,
    color: theme.colours.text,
  },
  statValueCompact: {
    fontSize: 22,
    lineHeight: 26,
  },
  statLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 1,
    color: theme.colours.subtle,
  },

  // Top songs
  shareActions: {
    flexDirection: 'row',
    marginTop: 16,
  },
  songActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
  },
  songRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 8,
    borderBottomWidth: StyleSheet.hairlineWidth,
    borderColor: theme.colours.border,
  },
  songRank: {
    width: 34,
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    // Faint is too dim for text under 24px
    color: theme.colours.subtle,
    textAlign: 'right',
  },
  songRankTop: {
    color: theme.colours.accent,
  },
  songText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  songTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  songTitlePlaying: {
    color: theme.colours.accent,
  },
  songArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  songMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.5,
    color: theme.colours.subtle,
    textAlign: 'right',
  },
  missing: {
    opacity: 0.55,
  },

  // Charts
  charts: {
    gap: 28,
  },
  chartRow: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 28,
  },
  chart: {
    gap: 10,
  },
  /** Side by side when there's room, stacked on a phone */
  chartRowItem: {
    flexGrow: 1,
    flexBasis: 280,
  },
  chartTitleRow: {
    flexDirection: 'row',
    alignItems: 'baseline',
    justifyContent: 'space-between',
    gap: 12,
  },
  chartTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  chartReadout: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.5,
    color: theme.colours.muted,
  },
  chartPlot: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 2,
    borderBottomWidth: 1,
    borderColor: theme.colours.borderStrong,
  },
  chartSlot: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'flex-end',
  },
  chartBar: {
    width: '100%',
    maxWidth: 24,
    borderTopLeftRadius: 4,
    borderTopRightRadius: 4,
    backgroundColor: theme.colours.borderStrong,
  },
  chartBarPeak: {
    backgroundColor: theme.colours.accent,
  },
  chartBarSelected: {
    backgroundColor: theme.colours.muted,
  },
  chartLabels: {
    flexDirection: 'row',
    gap: 2,
  },
  chartLabel: {
    flex: 1,
    fontFamily: theme.fonts.mono,
    fontSize: 9,
    color: theme.colours.subtle,
    textAlign: 'center',
  },
  persona: {
    gap: 4,
  },
  personaTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 28,
    lineHeight: 32,
    letterSpacing: -0.6,
    color: theme.colours.text,
  },
  personaDetail: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    color: theme.colours.muted,
  },

  // Moments
  moments: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 16,
  },
  moment: {
    flexGrow: 1,
    flexBasis: 220,
    gap: 6,
    padding: 18,
    borderRadius: 8,
    backgroundColor: theme.colours.surface,
    borderWidth: StyleSheet.hairlineWidth,
    borderColor: theme.colours.border,
  },
  momentValue: {
    fontFamily: theme.fonts.heading,
    fontSize: 24,
    lineHeight: 28,
    letterSpacing: -0.5,
    color: theme.colours.text,
  },
  momentDetail: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },

  // Home banner
  banner: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 16,
    padding: 18,
    borderRadius: 8,
    backgroundColor: theme.colours.surface,
    borderWidth: StyleSheet.hairlineWidth,
    borderColor: theme.colours.border,
  },
  bannerYear: {
    fontFamily: theme.fonts.heading,
    fontSize: 34,
    lineHeight: 38,
    letterSpacing: -1,
    color: theme.colours.accent,
  },
  bannerText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  bannerTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  bannerDetail: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
})
