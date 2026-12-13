/** How far an upload has got, so one interrupted part way can carry on */
export interface GetAudiobookUploadDto {
  uploadId: string
  title: string
  author: string
  files: AudiobookUploadFileItem[]
}

export interface AudiobookUploadFileItem {
  index: number
  fileName: string
  sizeBytes: number
  receivedBytes: number
}
