import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const RAIL_WIDTH = 72
export const TAB_BAR_HEIGHT = 64

export const makeLayoutStyles = (theme: Theme) => StyleSheet.create({
  shell: {
    flex: 1,
    backgroundColor: theme.colours.background,
  },
  shellRow: {
    flex: 1,
    flexDirection: 'row',
    minHeight: 0,
  },
  content: {
    flex: 1,
    minWidth: 0,
  },

  // Desktop rail
  rail: {
    width: RAIL_WIDTH,
    alignItems: 'center',
    gap: 8,
    paddingVertical: 20,
    borderRightWidth: 1,
    borderRightColor: theme.colours.border,
  },
  railLogo: {
    marginBottom: 20,
  },
  railSpacer: {
    flex: 1,
  },
  railButton: {
    width: 48,
    height: 48,
    borderRadius: 24,
    alignItems: 'center',
    justifyContent: 'center',
  },
  railButtonActive: {
    backgroundColor: theme.colours.raised,
  },
  railUpdate: {
    borderWidth: 1,
    borderColor: theme.colours.accent,
  },
  railUpdateDot: {
    position: 'absolute',
    top: 8,
    right: 8,
    width: 8,
    height: 8,
    borderRadius: 4,
    backgroundColor: theme.colours.accent,
  },

  // Account badge
  avatar: {
    alignItems: 'center',
    justifyContent: 'center',
    borderWidth: 2,
    borderColor: theme.colours.accent,
  },
  avatarLabel: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 13,
    color: theme.colours.text,
  },

  // Phone tab bar
  tabBar: {
    flexDirection: 'row',
    borderTopWidth: 1,
    borderTopColor: theme.colours.border,
    backgroundColor: theme.colours.background,
  },
  tab: {
    flex: 1,
    height: TAB_BAR_HEIGHT,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 4,
  },
  tabIndicator: {
    position: 'absolute',
    top: 0,
    width: 28,
    height: 3,
    borderBottomLeftRadius: 2,
    borderBottomRightRadius: 2,
    backgroundColor: theme.colours.accent,
  },
  tabLabel: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 11,
    color: theme.colours.muted,
  },
  tabLabelActive: {
    fontFamily: theme.fonts.bodySemiBold,
    color: theme.colours.text,
  },
})
