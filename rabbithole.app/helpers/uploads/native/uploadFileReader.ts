import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'
import { UploadFileReader } from '@/interfaces/uploads/UploadFileReader'
import * as FileSystem from 'expo-file-system/legacy'

/** Base64 to bytes: expo-file-system only hands back ranges of a file as base64 */
const base64ToBytes = (base64: string): ArrayBuffer => {
  const binary = atob(base64)
  const bytes = new Uint8Array(binary.length)

  for (let i = 0; i < binary.length; i++) {
    bytes[i] = binary.charCodeAt(i)
  }

  return bytes.buffer
}

/** Reads the range from the picker's copy of the file in the cache (content:// links can't be read by position) */
export const uploadFileReader: UploadFileReader = {
  readChunk: async (file: PickedUploadFile, offset: number, length: number) => {
    const base64 = await FileSystem.readAsStringAsync(file.uri, { encoding: FileSystem.EncodingType.Base64, position: offset, length })
    return base64ToBytes(base64)
  },
}
