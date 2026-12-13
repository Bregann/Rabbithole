export interface UploadAudiobookChunkDto {
  /** How much of the file has arrived, where the next chunk starts */
  receivedBytes: number
}
