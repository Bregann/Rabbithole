export interface StartAudiobookUploadRequest {
  /** With the author, names the book's folder (Author/Title); the files' own tags win for what's shown */
  title: string
  author: string
  /** The audio files in order, and at most one cover image */
  files: StartAudiobookUploadFileItem[]
}

export interface StartAudiobookUploadFileItem {
  fileName: string
  sizeBytes: number
}
