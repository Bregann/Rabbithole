export interface StartAudiobookUploadDto {
  uploadId: string
  /** How big each chunk should be; the last one of a file can be smaller */
  chunkSizeBytes: number
}
