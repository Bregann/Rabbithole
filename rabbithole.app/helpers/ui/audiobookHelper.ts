import { formatDuration, formatTotalDuration, pluralise } from '@/helpers/ui/formatHelper'
import { AudiobookChapterItem, GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { AudiobookSummaryItem } from '@/interfaces/api/audiobooks/GetAudiobooksDto'

type BookProgress = Pick<AudiobookSummaryItem, 'durationSeconds' | 'listenedSeconds' | 'isFinished'>

/** "FINISHED", "2 HR 10 MIN LEFT" once started, or the book's length */
export const audiobookProgressLabel = (book: BookProgress): string => {
  if (book.isFinished) {
    return 'FINISHED'
  }

  if (book.listenedSeconds > 0 && book.durationSeconds > 0) {
    return `${formatTotalDuration(Math.max(60, book.durationSeconds - book.listenedSeconds))} LEFT`
  }

  return book.durationSeconds > 0 ? formatTotalDuration(book.durationSeconds) : ''
}

/** How far through the book the listener is, 0 to 1; 0 once finished so the bar disappears */
export const audiobookProgressFraction = (book: BookProgress): number => {
  if (book.isFinished || book.durationSeconds <= 0) {
    return 0
  }

  return Math.min(1, book.listenedSeconds / book.durationSeconds)
}

/** "READ BY TOM HALE · 2021 · 12 CHAPTERS · 7 HR 20 MIN" */
export const audiobookMeta = (book: GetAudiobookDto): string =>
  [
    book.narrator !== null ? `READ BY ${book.narrator.toUpperCase()}` : null,
    book.year !== null ? String(book.year) : null,
    pluralise(book.chapters.length, 'CHAPTER'),
    formatTotalDuration(book.durationSeconds),
  ].filter((part) => part !== null).join(' · ')

/** The Play button's words: where it will start */
export const audiobookPlayLabel = (book: GetAudiobookDto): string => {
  if (book.resumePartId !== null) {
    return 'Resume'
  }

  return book.isFinished ? 'Listen again' : 'Play'
}

/** The chapter the listener is in: the last one in the playing part that starts at or before the position */
export const currentChapterIndex = (chapters: AudiobookChapterItem[], partId: string | null, position: number): number => {
  if (partId === null) {
    return -1
  }

  let current = -1
  chapters.forEach((chapter, index) => {
    if (chapter.partId === partId && chapter.startSeconds <= position + 0.5) {
      current = index
    }
  })

  return current
}

/** Where the chapter starts in the whole book, "1:02:03" */
export const chapterStartLabel = (chapter: AudiobookChapterItem): string => formatDuration(chapter.bookStartSeconds)
