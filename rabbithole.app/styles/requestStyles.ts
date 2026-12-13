import { Theme } from '@/constants/theme'
import { StatusTone } from '@/helpers/ui/requestHelper'
import { StyleSheet } from 'react-native'

/** The colour for a status, from the theme */
export const toneColour = (theme: Theme, tone: StatusTone): string => {
  switch (tone) {
    case 'positive':
      return theme.colours.positive
    case 'warning':
      return theme.colours.warning
    case 'negative':
      return theme.colours.negative
    default:
      return theme.colours.subtle
  }
}

export const makeRequestStyles = (theme: Theme) => StyleSheet.create({
  // Page header
  header: {
    gap: 8,
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: 12,
  },
  allowance: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.subtle,
  },
  allowanceUsed: {
    color: theme.colours.warning,
  },
  note: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 20,
    color: theme.colours.muted,
  },

  // Status pill: a dot and a mono label
  pill: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
  },
  pillDot: {
    width: 8,
    height: 8,
    borderRadius: 4,
  },
  pillLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 0.8,
  },

  // Soulseek status
  soulseekBar: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: 12,
    paddingVertical: 12,
    paddingHorizontal: 14,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  soulseekBarWarning: {
    borderColor: theme.colours.negative,
  },
  soulseekText: {
    flex: 1,
    minWidth: 200,
    gap: 3,
  },
  soulseekTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  soulseekHint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    lineHeight: 18,
    color: theme.colours.muted,
  },

  // YouTube
  youTubeForm: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 12,
    maxWidth: 720,
  },
  youTubeFormCompact: {
    flexDirection: 'column',
    alignItems: 'stretch',
  },
  youTubeField: {
    flex: 1,
  },
  youTubeHint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },

  // Request rows
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 12,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  rowText: {
    flex: 1,
    minWidth: 0,
    gap: 4,
  },
  rowTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  rowMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },
  rowMessage: {
    fontFamily: theme.fonts.body,
    fontSize: 12.5,
    color: theme.colours.muted,
  },
  rowActions: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  rowActionsCompact: {
    flexDirection: 'column',
    alignItems: 'flex-end',
    gap: 6,
  },
  progressTrack: {
    height: 3,
    borderRadius: 2,
    backgroundColor: theme.colours.raised,
    overflow: 'hidden',
    maxWidth: 260,
  },
  progressFill: {
    height: 3,
    backgroundColor: theme.colours.warning,
  },
  badge: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
  },

  // Request search modal
  modalSheet: {
    maxHeight: 520,
  },
  modalHint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    lineHeight: 18,
    color: theme.colours.muted,
  },
  resultsHeading: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.subtle,
    marginTop: 6,
  },
})
