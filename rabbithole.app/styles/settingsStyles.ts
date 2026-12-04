import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeSettingsStyles = (theme: Theme) => StyleSheet.create({
  content: {
    width: '100%',
    maxWidth: 760,
  },
  section: {
    gap: 16,
    paddingTop: 24,
    borderTopWidth: 1,
    borderTopColor: theme.colours.border,
  },
  sectionTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    letterSpacing: -0.3,
    color: theme.colours.text,
  },
  row: {
    gap: 10,
  },
  rowInline: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    gap: 16,
  },
  rowText: {
    flex: 1,
    gap: 4,
  },
  rowLabel: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  rowHint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  options: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  swatches: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  themeSwatch: {
    width: 116,
    gap: 8,
    padding: 8,
    borderRadius: 8,
    borderWidth: 2,
    borderColor: 'transparent',
  },
  swatchSelected: {
    borderColor: theme.colours.accent,
  },
  themePreview: {
    height: 64,
    borderRadius: 4,
    borderWidth: 1,
    padding: 8,
    gap: 6,
    justifyContent: 'flex-end',
  },
  themePreviewBar: {
    height: 6,
    borderRadius: 3,
  },
  swatchLabel: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 13,
    color: theme.colours.text,
  },
  accentSwatch: {
    width: 44,
    height: 44,
    borderRadius: 22,
    borderWidth: 2,
    borderColor: 'transparent',
    alignItems: 'center',
    justifyContent: 'center',
  },
  accentDot: {
    width: 32,
    height: 32,
    borderRadius: 16,
    alignItems: 'center',
    justifyContent: 'center',
  },
  account: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  accountText: {
    flex: 1,
    gap: 3,
  },
  version: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.8,
    color: theme.colours.subtle,
  },
})
