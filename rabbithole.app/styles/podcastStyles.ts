import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makePodcastStyles = (theme: Theme) => StyleSheet.create({
  // Episode rows
  episodeRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 14,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  episodeRowPressed: {
    backgroundColor: theme.colours.surface,
  },
  episodeText: {
    flex: 1,
    minWidth: 0,
    gap: 4,
  },
  episodeKicker: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.6,
    color: theme.colours.subtle,
  },
  episodeTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    lineHeight: 20,
    color: theme.colours.text,
  },
  episodeTitlePlayed: {
    color: theme.colours.muted,
  },
  episodePlayed: {
    opacity: 0.5,
  },
  episodeTitleCurrent: {
    color: theme.colours.accent,
  },
  episodeSummary: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    lineHeight: 19,
    color: theme.colours.muted,
  },
  episodeProgressRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    marginTop: 2,
  },
  episodeProgressLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.muted,
  },
  episodeProgressTrack: {
    width: 80,
    height: 3,
    borderRadius: 2,
    backgroundColor: theme.colours.raised,
    overflow: 'hidden',
  },
  episodeProgressFill: {
    height: 3,
    backgroundColor: theme.colours.accent,
  },
  episodeButtons: {
    flexDirection: 'row',
    alignItems: 'center',
  },

  // Podcast page
  description: {
    maxWidth: 720,
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  showAllRow: {
    alignItems: 'flex-start',
    paddingTop: 8,
  },
  episodeToolbar: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'space-between',
    flexWrap: 'wrap',
    gap: 12,
    paddingBottom: 12,
  },
  episodeFilters: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  episodeSortButton: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
  },
  headerRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 16,
    flexWrap: 'wrap',
  },

  // Search and add by link
  searchResultRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 10,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  searchResultMain: {
    flex: 1,
    minWidth: 0,
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
  },
  searchResultMainPressed: {
    opacity: 0.6,
  },
  searchResultTitle: {
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  searchResultAuthor: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  linkForm: {
    flexDirection: 'row',
    alignItems: 'flex-end',
    gap: 12,
    maxWidth: 720,
  },
  linkFormCompact: {
    flexDirection: 'column',
    alignItems: 'stretch',
  },
  linkField: {
    flex: 1,
  },
  hint: {
    maxWidth: 640,
    fontFamily: theme.fonts.body,
    fontSize: 13,
    lineHeight: 19,
    color: theme.colours.muted,
  },
})
