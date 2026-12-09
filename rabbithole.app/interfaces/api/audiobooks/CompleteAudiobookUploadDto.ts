export interface CompleteAudiobookUploadDto {
  /** The book in the library; null when its files were read as several books, or the scan couldn't read it */
  audiobookId: number | null
}
