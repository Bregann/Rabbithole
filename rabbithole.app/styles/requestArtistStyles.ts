import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeRequestArtistStyles = (theme: Theme) => StyleSheet.create({
  // Fanart across the top of the page
  banner: {
    height: 220,
    borderRadius: 10,
    overflow: 'hidden',
    backgroundColor: theme.colours.surface,
  },
  bannerCompact: {
    height: 140,
  },
  bannerImage: {
    width: '100%',
    height: '100%',
    opacity: 0.85,
  },

  overview: {
    gap: 6,
    maxWidth: 760,
  },
  overviewText: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  overviewToggle: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.accent,
  },

  // A group of albums (Albums, EPs, Singles) in a bordered panel, as on Lidarr's artist page
  group: {
    borderWidth: 1,
    borderColor: theme.colours.border,
    borderRadius: 10,
    backgroundColor: theme.colours.surface,
    paddingHorizontal: 16,
  },
  groupHeader: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    paddingVertical: 14,
  },
  groupTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 20,
    color: theme.colours.text,
  },
  groupCount: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },
  groups: {
    gap: 18,
  },
  hint: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
})
