import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'
import { UploadFileReader } from '@/interfaces/uploads/UploadFileReader'

/** A slice of the browser's File: nothing is read until the request sends it */
export const uploadFileReader: UploadFileReader = {
  readChunk: async (file: PickedUploadFile, offset: number, length: number) => {
    if (file.file === undefined) {
      throw new Error(`Couldn't read ${file.name}`)
    }

    return file.file.slice(offset, offset + length)
  },
}
