import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makePlayerStyles = (theme: Theme) => StyleSheet.create({
  // Desktop player bar
  bar: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 24,
    paddingVertical: 12,
    paddingHorizontal: 20,
    backgroundColor: theme.colours.surface,
    borderTopWidth: 1,
    borderTopColor: theme.colours.border,
  },
  barNowPlaying: {
    flex: 1,
    minWidth: 0,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  barCentre: {
    flex: 2,
    minWidth: 0,
    alignItems: 'center',
    gap: 4,
  },
  barRight: {
    flex: 1,
    minWidth: 0,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'flex-end',
    gap: 12,
  },
  songText: {
    flexShrink: 1,
    minWidth: 0,
    gap: 3,
  },
  songTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  songArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  nothingPlaying: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.subtle,
  },
  transport: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  transportLarge: {
    alignSelf: 'stretch',
    justifyContent: 'space-between',
    paddingHorizontal: 4,
  },
  seekRow: {
    width: '100%',
    maxWidth: 600,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  seekTime: {
    minWidth: 36,
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },
  seekTimeEnd: {
    textAlign: 'right',
  },
  seekColumn: {
    gap: 8,
  },
  seekLabels: {
    flexDirection: 'row',
    justifyContent: 'space-between',
  },
  qualityBadge: {
    paddingVertical: 3,
    paddingHorizontal: 6,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    borderRadius: 3,
  },
  qualityLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    color: theme.colours.muted,
  },
  speedButton: {
    minWidth: 44,
    height: 28,
    paddingHorizontal: 8,
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    borderRadius: 14,
  },
  speedButtonLarge: {
    minWidth: 52,
    height: 34,
    borderRadius: 17,
  },
  speedButtonPressed: {
    backgroundColor: theme.colours.raised,
  },
  speedButtonChanged: {
    borderColor: theme.colours.accent,
  },
  speedLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.text,
  },
  speedLabelChanged: {
    color: theme.colours.accent,
  },

  // Speed picker
  speedStepper: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 20,
  },
  speedValue: {
    minWidth: 96,
    textAlign: 'center',
    fontFamily: theme.fonts.mono,
    fontSize: 28,
    color: theme.colours.text,
  },
  speedPresets: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  speedCustom: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 10,
  },
  speedCustomField: {
    flex: 1,
  },
  speedHint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  speedHintError: {
    color: theme.colours.negative,
  },
  volume: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
    width: 140,
  },

  // Slider
  slider: {
    flex: 1,
    height: 20,
    justifyContent: 'center',
    cursor: 'pointer',
  },
  sliderTrack: {
    height: 4,
    borderRadius: 2,
    backgroundColor: theme.colours.border,
    overflow: 'visible',
  },
  sliderTrackStrong: {
    backgroundColor: theme.colours.borderStrong,
  },
  sliderBuffered: {
    position: 'absolute',
    left: 0,
    top: 0,
    bottom: 0,
    borderRadius: 2,
    backgroundColor: theme.colours.buffered,
  },
  sliderFill: {
    position: 'absolute',
    left: 0,
    top: 0,
    bottom: 0,
    borderRadius: 2,
    backgroundColor: theme.colours.accent,
  },
  sliderFillText: {
    backgroundColor: theme.colours.text,
  },
  sliderKnob: {
    position: 'absolute',
    backgroundColor: theme.colours.text,
  },

  // Queue panel
  queuePanel: {
    width: 320,
    borderLeftWidth: 1,
    borderLeftColor: theme.colours.border,
  },
  queueContent: {
    paddingVertical: 24,
    paddingHorizontal: 20,
    gap: 20,
  },
  queueHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  queueTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 20,
    color: theme.colours.text,
  },
  queueGroup: {
    gap: 10,
  },
  queueNowPlaying: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
  },
  queueNowTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.accent,
  },
  queueNextHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingBottom: 8,
  },
  queueClear: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 12,
    color: theme.colours.muted,
  },
  queueRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    height: 52,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  queueRowCompact: {
    height: 48,
  },
  queueRowText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  queueRowTitle: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.text,
  },
  queueRowArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 12,
    color: theme.colours.muted,
  },
  queueEmpty: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.subtle,
    paddingTop: 8,
  },
  cacheStatus: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.4,
    color: theme.colours.subtle,
  },
  cacheStatusCached: {
    color: theme.colours.accent,
  },
  cacheStatusDownloading: {
    color: theme.colours.text,
  },

  // Phone mini player
  mini: {
    position: 'absolute',
    left: 8,
    right: 8,
    height: 60,
    borderRadius: 6,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.floating,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
    paddingLeft: 8,
    paddingRight: 4,
    overflow: 'hidden',
  },
  miniSwipe: {
    flex: 1,
    minWidth: 0,
    alignSelf: 'stretch',
  },
  miniInfo: {
    flex: 1,
    minWidth: 0,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
  },
  miniTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  miniArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 12,
    color: theme.colours.muted,
  },
  miniProgressTrack: {
    position: 'absolute',
    left: 0,
    right: 0,
    bottom: 0,
    height: 2,
    backgroundColor: theme.colours.border,
  },
  miniProgressFill: {
    height: 2,
    backgroundColor: theme.colours.accent,
  },

  // Now playing
  nowPlaying: {
    flex: 1,
    overflow: 'hidden',
    backgroundColor: theme.colours.background,
  },
  nowPlayingContent: {
    flexGrow: 1,
    width: '100%',
    maxWidth: 520,
    alignSelf: 'center',
    paddingTop: 12,
    paddingHorizontal: 16,
    gap: 20,
  },
  /** Lyrics beside the player: room for both columns */
  nowPlayingContentWide: {
    maxWidth: 1120,
  },
  /** The player on its own: the page's gap between parts, and it fills the page so up next sits at the bottom */
  nowPlayingSingleColumn: {
    flexGrow: 1,
    gap: 20,
  },
  nowPlayingColumns: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 48,
  },
  nowPlayingPlayerColumn: {
    width: 488,
    gap: 20,
  },
  nowPlayingLyricsColumn: {
    flex: 1,
    minWidth: 0,
  },
  nowPlayingHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  nowPlayingSource: {
    flex: 1,
    minWidth: 0,
    alignItems: 'center',
    gap: 2,
  },
  nowPlayingSourceLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.8,
    color: theme.colours.accent,
  },
  nowPlayingSourceName: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 13,
    color: theme.colours.text,
  },
  // Full-bleed band the height of the cover: the rings are clipped to it, so they never cross the header or title
  /** Header, artwork and title: one swipe area, spaced like the rest of the page */
  nowPlayingSwipe: {
    alignSelf: 'stretch',
    gap: 20,
  },
  artworkBand: {
    alignSelf: 'stretch',
    marginHorizontal: -16,
    overflow: 'hidden',
    alignItems: 'center',
    justifyContent: 'center',
  },
  artworkRing: {
    position: 'absolute',
    borderWidth: 1,
    borderColor: theme.colours.border,
  },
  nowPlayingTitleRow: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 12,
    paddingHorizontal: 8,
  },
  nowPlayingTitleText: {
    flex: 1,
    minWidth: 0,
    gap: 4,
  },
  nowPlayingTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 30,
    lineHeight: 33,
    letterSpacing: -0.9,
    color: theme.colours.text,
  },
  nowPlayingArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 15,
    color: theme.colours.muted,
  },
  nowPlayingSeek: {
    paddingHorizontal: 8,
  },
  upNext: {
    marginTop: 'auto',
    marginHorizontal: -16,
    paddingTop: 8,
    paddingHorizontal: 20,
    paddingBottom: 16,
    borderTopLeftRadius: 14,
    borderTopRightRadius: 14,
    borderTopWidth: 1,
    borderTopColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  upNextHandle: {
    alignSelf: 'center',
    width: 36,
    height: 4,
    borderRadius: 2,
    backgroundColor: theme.colours.borderStrong,
    marginBottom: 12,
  },
  upNextHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    paddingBottom: 6,
  },
  queueSheetLayer: {
    ...StyleSheet.absoluteFill,
    zIndex: 10,
  },
  queueSheetBackdrop: {
    ...StyleSheet.absoluteFill,
    backgroundColor: theme.colours.overlay,
  },
  queueSheetBackdropPress: {
    flex: 1,
  },
  queueSheet: {
    position: 'absolute',
    left: 0,
    right: 0,
    bottom: 0,
    borderTopLeftRadius: 16,
    borderTopRightRadius: 16,
    borderTopWidth: 1,
    borderTopColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  /** The draggable part: handle and title */
  queueSheetTop: {
    paddingTop: 8,
    paddingHorizontal: 20,
    paddingBottom: 12,
  },
  queueSheetContent: {
    paddingHorizontal: 20,
    gap: 20,
  },
})
