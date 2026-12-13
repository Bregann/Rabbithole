import { Theme } from '@/constants/theme'
import { StyleSheet } from 'react-native'

export const makeAudiobookStyles = (theme: Theme) => StyleSheet.create({
  // Book page
  description: {
    maxWidth: 720,
    fontFamily: theme.fonts.body,
    fontSize: 14,
    lineHeight: 21,
    color: theme.colours.muted,
  },
  progressRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    maxWidth: 480,
  },
  progressTrack: {
    flex: 1,
    height: 4,
    borderRadius: 2,
    backgroundColor: theme.colours.raised,
    overflow: 'hidden',
  },
  progressFill: {
    height: 4,
    backgroundColor: theme.colours.accent,
  },
  progressLabel: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.6,
    color: theme.colours.muted,
  },

  // Upload
  uploadForm: {
    gap: 16,
    maxWidth: 560,
  },
  uploadHint: {
    maxWidth: 560,
    fontFamily: theme.fonts.body,
    fontSize: 13,
    lineHeight: 19,
    color: theme.colours.muted,
  },
  uploadFileRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 12,
    paddingVertical: 8,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  uploadFileSize: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    letterSpacing: 0.6,
    color: theme.colours.muted,
  },
  uploadActions: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    gap: 12,
  },
  uploadChooseButton: {
    alignSelf: 'flex-start',
  },
  uploadProblem: {
    fontFamily: theme.fonts.body,
    fontSize: 13,
    color: theme.colours.muted,
  },
  uploadProgress: {
    gap: 8,
    maxWidth: 560,
  },

  // Chapters
  chapterRow: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 14,
    paddingVertical: 12,
    paddingHorizontal: 4,
    borderTopWidth: 1,
    borderTopColor: theme.colours.raised,
  },
  chapterRowPressed: {
    backgroundColor: theme.colours.surface,
  },
  chapterNumber: {
    width: 28,
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.subtle,
  },
  chapterTitle: {
    flex: 1,
    minWidth: 0,
    fontFamily: theme.fonts.bodySemiBold,
    fontSize: 15,
    color: theme.colours.text,
  },
  chapterTitleCurrent: {
    color: theme.colours.accent,
  },
  chapterTime: {
    fontFamily: theme.fonts.mono,
    fontSize: 12,
    color: theme.colours.muted,
  },
  chapterTimes: {
    alignItems: 'flex-end',
    gap: 2,
  },
  chapterDuration: {
    fontFamily: theme.fonts.mono,
    fontSize: 11,
    color: theme.colours.subtle,
  },
})
