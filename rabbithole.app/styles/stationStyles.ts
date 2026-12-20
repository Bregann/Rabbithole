import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeStationStyles = (theme: Theme) => StyleSheet.create({
  // Rabbithole Radio, at the top of the Radio page
  hero: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 20,
    padding: 24,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  heroCompact: {
    flexDirection: 'column',
    alignItems: 'stretch',
    padding: 18,
    gap: 16,
  },
  heroText: {
    flexGrow: 1,
    flexBasis: 280,
    minWidth: 0,
    gap: 6,
  },
  heroTextCompact: {
    flexBasis: 'auto',
  },
  heroTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 32,
    lineHeight: 36,
    letterSpacing: -1,
    color: theme.colours.text,
  },
  heroDetail: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 20,
    color: theme.colours.muted,
  },
  // What's on air now, above the stations, with Stop
  onAirBar: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    alignItems: 'center',
    gap: 12,
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderRadius: 10,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
  },
  onAirName: {
    flexGrow: 1,
    flexShrink: 1,
    minWidth: 0,
    fontFamily: theme.fonts.body,
    fontSize: 15,
    color: theme.colours.text,
  },
  onAirRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  onAir: {
    alignSelf: 'flex-start',
    paddingHorizontal: 8,
    paddingVertical: 3,
    borderRadius: 4,
    backgroundColor: theme.colours.accent,
  },
  onAirLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.onAccent,
  },
  // One station in a grid: a decade, genre or playlist
  tile: {
    minHeight: 112,
    padding: 14,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
    justifyContent: 'space-between',
    gap: 12,
  },
  tileOnAir: {
    borderColor: theme.colours.accent,
  },
  tileTop: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    justifyContent: 'space-between',
    gap: 8,
    minHeight: 28,
  },
  tileName: {
    fontFamily: theme.fonts.headingMedium,
    fontSize: 17,
    lineHeight: 21,
    color: theme.colours.text,
  },
  tileDetail: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },
  // Home's way in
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
