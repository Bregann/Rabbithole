/** Where a chunk goes (sent as the query string); the chunk itself is the request body */
export interface UploadAudiobookChunkRequest {
  uploadId: string
  fileIndex: number
  /** Must be how much of the file has arrived so far: chunks go in order */
  offset: number
}
