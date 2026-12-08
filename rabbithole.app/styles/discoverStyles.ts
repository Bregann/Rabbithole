import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeDiscoverStyles = (theme: Theme) => StyleSheet.create({
  // Page header
  header: {
    gap: 6,
  },
  source: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1,
    color: theme.colours.subtle,
  },

  // Made-for-you cover: the logo's rings sinking into the hole
  madeForYouCover: {
    width: '100%',
    aspectRatio: 1,
    borderRadius: 6,
    overflow: 'hidden',
    backgroundColor: theme.colours.raised,
  },
  madeForYouCoverLabel: {
    position: 'absolute',
    top: 12,
    left: 12,
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 1.2,
    color: theme.colours.text,
  },

  // Top artists
  artistTile: {
    alignItems: 'center',
    gap: 8,
  },
  artistName: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 14,
    color: theme.colours.text,
    textAlign: 'center',
  },
  artistMeta: {
    fontFamily: theme.fonts.mono,
    fontSize: 10,
    letterSpacing: 0.5,
    color: theme.colours.subtle,
    textAlign: 'center',
  },
  artistMetaMissing: {
    color: theme.colours.faint,
  },

  // Made-for-you page
  madeForYouDescription: {
    maxWidth: 640,
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  madeForYouDescriptionCompact: {
    textAlign: 'center',
  },

  // Songs the library doesn't have
  missingRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    height: 56,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  missingCover: {
    opacity: 0.7,
  },
  missingIndexColumn: {
    width: 26,
  },
  missingButtonColumn: {
    width: 32,
  },
  missingTitle: {
    fontFamily: theme.fonts.bodyMedium,
    fontSize: 14,
    color: theme.colours.muted,
  },
  missingArtist: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.subtle,
  },

  // Link ListenBrainz
  linkCard: {
    gap: 16,
    padding: 24,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: theme.colours.border,
    backgroundColor: theme.colours.surface,
    maxWidth: 560,
  },
  linkCardCompact: {
    padding: 18,
  },
  linkTitle: {
    fontFamily: theme.fonts.heading,
    fontSize: 22,
    letterSpacing: -0.3,
    color: theme.colours.text,
  },
  linkMessage: {
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  linkActions: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 10,
  },
  linkField: {
    flex: 1,
  },

  // Explore (graph and requests)
  exploreCard: {
    maxWidth: 760,
  },
  exploreActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
  },
  headerActions: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 10,
    marginTop: 8,
  },
})
