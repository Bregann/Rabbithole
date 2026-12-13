/** A finished download: the server's answer and, when it was 200, the saved file's size */
export interface SavedFile {
  status: number
  bytes: number
}

/**
 * Where downloads are kept on this device: files that stay until they're removed (unlike the cache, which keeps only
 * the last few songs), and the index of what's downloaded. Implemented by helpers/downloads/native (the app's documents
 * folder) and helpers/downloads/web (Cache Storage).
 */
export interface DownloadStorage {
  /** False where nothing can be kept, e.g. a web page that isn't https */
  isSupported: () => boolean
  readIndex: () => Promise<string | null>
  writeIndex: (_json: string) => Promise<void>
  /** Downloads `url` into the named file. Rejects only when the server can't be reached */
  saveFile: (_name: string, _url: string, _onProgress: (_fraction: number) => void) => Promise<SavedFile>
  /** A URL the player or an image can open the file at, or null when it isn't saved */
  fileUrl: (_name: string) => Promise<string | null>
  deleteFile: (_name: string) => Promise<void>
  /** Every saved file's name, to clear out ones nothing needs */
  listFiles: () => Promise<string[]>
  deleteAll: () => Promise<void>
  /** Room left for downloads in bytes, or null when the platform won't say */
  freeBytes: () => Promise<number | null>
}
