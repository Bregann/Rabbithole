import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'

/**
 * Reads a picked file a piece at a time, so a book of a gigabyte or two is never held in memory whole. Implemented by
 * helpers/uploads/native (expo-file-system) and helpers/uploads/web (the browser's File).
 */
export interface UploadFileReader {
  /** The bytes from offset, at most length of them, ready to send as a request body */
  readChunk: (_file: PickedUploadFile, _offset: number, _length: number) => Promise<Blob | ArrayBuffer>
}
