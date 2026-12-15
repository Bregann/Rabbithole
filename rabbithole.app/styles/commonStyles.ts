import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeCommonStyles = (theme: Theme) => StyleSheet.create({
  // Buttons
  button: {
    height: 40,
    paddingHorizontal: 18,
    borderRadius: 20,
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 8,
  },
  buttonLarge: {
    height: 44,
    borderRadius: 22,
  },
  buttonPrimary: {
    backgroundColor: theme.colours.accent,
  },
  buttonOutline: {
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
  },
  buttonPressed: {
    opacity: 0.75,
  },
  buttonDisabled: {
    opacity: 0.45,
  },
  buttonLabel: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.text,
  },
  buttonLabelPrimary: {
    fontFamily: theme.fonts.bodySemiBold,
    color: theme.colours.onAccent,
  },
  iconButton: {
    alignItems: 'center',
    justifyContent: 'center',
  },
  iconButtonSolid: {
    backgroundColor: theme.colours.text,
  },
  iconButtonRaised: {
    backgroundColor: theme.colours.raised,
  },

  // Chips
  chip: {
    height: 34,
    paddingHorizontal: 14,
    borderRadius: 17,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    alignItems: 'center',
    justifyContent: 'center',
  },
  chipActive: {
    backgroundColor: theme.colours.accent,
    borderColor: theme.colours.accent,
  },
  chipLabel: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 13,
    color: theme.colours.text,
  },
  tagLink: {
    height: 26,
    paddingHorizontal: 10,
    borderRadius: 13,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    alignItems: 'center',
    justifyContent: 'center',
  },
  tagLinkLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.5,
    color: theme.colours.text,
  },
  chipLabelActive: {
    fontFamily: theme.fonts.bodySemiBold,
    color: theme.colours.onAccent,
  },

  // Covers
  cover: {
    overflow: 'hidden',
    backgroundColor: theme.colours.raised,
    alignItems: 'center',
    justifyContent: 'center',
  },
  coverImage: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
  },
  coverBadge: {
    position: 'absolute',
    left: 8,
    bottom: 8,
    paddingVertical: 3,
    paddingHorizontal: 6,
    borderRadius: 3,
    backgroundColor: theme.colours.overlay,
  },
  coverBadgeLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.6,
    color: theme.colours.text,
  },

  // Section headers ("01 Recently played")
  sectionHeader: {
    flexDirection: 'row',
    alignItems: 'baseline',
    gap: 14,
  },
  sectionNumber: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.accent,
  },
  sectionTitle: {
    flex: 1,
    fontFamily: theme.fonts.heading,
    fontSize: 26,
    letterSpacing: -0.3,
    color: theme.colours.text,
  },
  sectionTitleCompact: {
    fontSize: 21,
  },
  sectionLink: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 13,
    color: theme.colours.muted,
  },

  // Media tiles (album / playlist cards)
  tile: {
    gap: 8,
    minWidth: 0,
  },
  tileTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  tileSubtitle: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  tileProgressTrack: {
    height: 3,
    borderRadius: 2,
    backgroundColor: theme.colours.raised,
    overflow: 'hidden',
  },
  tileProgressFill: {
    height: 3,
    backgroundColor: theme.colours.accent,
  },
  tileMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.subtle,
  },
  grid: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    columnGap: 20,
    rowGap: 24,
  },
  shelf: {
    gap: 14,
    paddingRight: 16,
  },

  // Track rows
  trackRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    height: 56,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  trackRowPressed: {
    backgroundColor: theme.colours.surface,
  },
  trackIndex: {
    width: 26,
    textAlign: 'right',
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.subtle,
  },
  trackIndexBig: {
    width: 26,
    textAlign: 'right',
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    color: theme.colours.faint,
  },
  trackText: {
    flex: 1,
    minWidth: 0,
    gap: 2,
  },
  trackTitle: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.text,
  },
  trackTitleCurrent: {
    color: theme.colours.accent,
  },
  trackArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  trackAlbum: {
    flex: 0.8,
    minWidth: 0,
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  /** Sizes to the name, so only the name opens the page */
  trackLink: {
    alignSelf: 'flex-start',
    maxWidth: '100%',
  },
  trackLinkHovered: {
    color: theme.colours.text,
    textDecorationLine: 'underline',
  },
  trackMono: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },
  trackDuration: {
    width: 44,
    textAlign: 'right',
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },

  // List rows (library)
  listRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    height: 66,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  listRowText: {
    flex: 1,
    minWidth: 0,
    gap: 3,
  },
  listRowTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
  },
  listRowMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },

  // States
  stateContainer: {
    flex: 1,
    minHeight: 240,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
    padding: 24,
  },
  stateTitle: {
    fontFamily: theme.fonts.headingMedium,
    fontSize: 20,
    color: theme.colours.text,
    textAlign: 'center',
  },
  stateMessage: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    color: theme.colours.muted,
    textAlign: 'center',
    maxWidth: 360,
  },

  // Labels
  monoLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.9,
    color: theme.colours.muted,
  },
  monoLabelAccent: {
    color: theme.colours.accent,
  },

  // Text input
  input: {
    height: 48,
    paddingHorizontal: 16,
    borderRadius: 6,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    backgroundColor: theme.colours.surface,
    fontFamily: theme.fonts.body,
    fontSize: 15,
    color: theme.colours.text,
    // The accent border shows focus, so the web's own focus ring is turned off
    ...({ outlineStyle: 'none' } as object),
  },
  inputFocused: {
    borderColor: theme.colours.accent,
  },
  inputRow: {
    justifyContent: 'center',
  },
  /** Room for a button inside the end of the field */
  inputWithTrailing: {
    paddingRight: 52,
  },
  inputTrailing: {
    position: 'absolute',
    right: 4,
  },
  inputLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.9,
    color: theme.colours.muted,
  },

  // Modals
  modalBackdrop: {
    flex: 1,
    backgroundColor: theme.colours.overlay,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 16,
  },
  modalSheet: {
    width: '100%',
    maxWidth: 420,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
    padding: 20,
    gap: 16,
  },
  modalSheetWide: {
    maxWidth: 640,
  },
  modalTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    letterSpacing: -0.3,
    color: theme.colours.text,
  },
  modalMessage: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 20,
    color: theme.colours.muted,
  },
  modalActions: {
    flexDirection: 'row',
    justifyContent: 'flex-end',
    gap: 10,
  },
  menuItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    height: 48,
    paddingHorizontal: 4,
  },
  menuItemLabel: {
    flex: 1,
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 15,
    color: theme.colours.text,
  },
  /** Desktop right-click menu: tighter rows */
  menuItemCompact: {
    gap: 12,
    height: 36,
    paddingHorizontal: 10,
    borderRadius: 4,
  },
  menuItemLabelCompact: {
    fontSize: 14,
  },
  menuItemHovered: {
    backgroundColor: theme.colours.raised,
  },
  contextMenuBackdrop: {
    flex: 1,
  },
  contextMenu: {
    position: 'absolute',
    padding: 6,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: theme.colours.borderStrong,
    backgroundColor: theme.colours.floating,
  },
  contextMenuMeasuring: {
    opacity: 0,
  },
  menuHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    paddingBottom: 12,
    borderBottomWidth: 1,
    borderBottomColor: theme.colours.border,
  },

  // Toasts
  toastHost: {
    position: 'absolute',
    left: 0,
    right: 0,
    top: 16,
    alignItems: 'center',
    gap: 8,
    pointerEvents: 'box-none',
  },
  toast: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    maxWidth: 420,
    marginHorizontal: 16,
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.floating,
  },
  toastDot: {
    width: 8,
    height: 8,
    borderRadius: 4,
    backgroundColor: theme.colours.muted,
  },
  toastDotError: {
    backgroundColor: theme.colours.accent,
  },
  toastLabel: {
    flexShrink: 1,
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.text,
  },
})
