import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeGraphStyles = (theme: Theme) => StyleSheet.create({
  // Page
  header: {
    gap: 6,
  },
  source: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.subtle,
  },
  layout: {
    flexDirection: 'row',
    gap: 24,
    alignItems: 'flex-start',
  },

  // Canvas
  canvas: {
    flex: 1,
    minWidth: 0,
    height: 620,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
    overflow: 'hidden',
  },
  linkLayer: {
    position: 'absolute',
    left: 0,
    top: 0,
  },
  node: {
    position: 'absolute',
    alignItems: 'center',
    gap: 4,
  },
  nodeImage: {
    borderWidth: 2,
    borderColor: theme.colours.surface,
    borderRadius: 999,
  },
  nodeImageSelected: {
    borderColor: theme.colours.accent,
  },
  nodeImageOwned: {
    opacity: 0.55,
  },
  nodeLabel: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 11.5,
    color: theme.colours.text,
    textAlign: 'center',
  },
  nodeLabelCentre: {
    fontFamily: theme.fonts.heading,
    fontSize: 15,
  },
  nodeLabelOwned: {
    color: theme.colours.subtle,
  },
  legend: {
    position: 'absolute',
    left: 14,
    bottom: 12,
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
  },

  // Panel
  panel: {
    width: 340,
    gap: 14,
    padding: 18,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  panelCompact: {
    width: '100%',
    padding: 0,
    borderWidth: 0,
  },
  panelTop: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  panelText: {
    flex: 1,
    minWidth: 0,
    gap: 4,
  },
  panelKicker: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 1,
    color: theme.colours.accent,
  },
  panelName: {
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    letterSpacing: -0.4,
    color: theme.colours.text,
  },
  panelMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    color: theme.colours.subtle,
  },
  panelActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  panelHeading: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 1,
    color: theme.colours.subtle,
  },

  // Top tracks
  track: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    height: 52,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  trackText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  trackTitle: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 13.5,
    color: theme.colours.text,
  },
  trackTitlePlaying: {
    color: theme.colours.accent,
  },
  trackMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    color: theme.colours.muted,
  },

  // Phone list
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    height: 66,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  rowText: {
    flex: 1,
    minWidth: 0,
    gap: 3,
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
  rowOwned: {
    fontFamily: theme.fonts.mono,
    fontSize: 10.5,
    letterSpacing: 0.6,
    color: theme.colours.subtle,
  },
})
