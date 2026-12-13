/** A file chosen for upload, as the document picker gives it */
export interface PickedUploadFile {
  name: string
  sizeBytes: number
  /** A file:// copy in the cache on Android, a blob: URL on the web */
  uri: string
  /** The browser's File, on the web only */
  file?: File
}
