import { MediaKind } from '@/interfaces/api/enums/MediaKind'

/** A place in a podcast episode or audiobook part that couldn't reach the server yet (no connection) */
export interface PendingSpokenProgress {
  kind: Extract<MediaKind, 'Episode' | 'AudiobookPart'>
  positionSeconds: number
  /** When it was saved (ms since 1970): the newest place in a book is where it resumes */
  savedAt: number
}
