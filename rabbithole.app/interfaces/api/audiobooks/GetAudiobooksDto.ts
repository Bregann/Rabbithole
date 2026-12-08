export interface GetAudiobooksDto {
  /** False until the AudiobooksPath setting is added */
  isEnabled: boolean
  /** Started and not finished, most recently listened to first */
  inProgress: AudiobookSummaryItem[]
  /** Every book, by author then title */
  audiobooks: AudiobookSummaryItem[]
}

export interface AudiobookSummaryItem {
  id: number
  title: string
  author: string | null
  coverArtId: string | null
  durationSeconds: number
  /** How far into the whole book this user is */
  listenedSeconds: number
  isFinished: boolean
}
