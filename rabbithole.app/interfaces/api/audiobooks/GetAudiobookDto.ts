import { SongItem } from '@/interfaces/api/shared/SongItem'

export interface GetAudiobookDto {
  id: number
  title: string
  author: string | null
  narrator: string | null
  description: string | null
  year: number | null
  coverArtId: string | null
  durationSeconds: number
  listenedSeconds: number
  isFinished: boolean
  /** The part to resume from, and where in it. Null when the book hasn't been started or is finished */
  resumePartId: string | null
  resumePositionSeconds: number
  /** The book's files, in order, ready to queue */
  parts: SongItem[]
  chapters: AudiobookChapterItem[]
}

export interface AudiobookChapterItem {
  title: string
  /** The part it's in, and where it starts in that part */
  partId: string
  startSeconds: number
  /** Where it starts in the whole book */
  bookStartSeconds: number
  durationSeconds: number
}
