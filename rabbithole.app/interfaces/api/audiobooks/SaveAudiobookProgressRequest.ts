export interface SaveAudiobookProgressRequest {
  /** The part playing, as its media id (bookpart-40) */
  partId: string
  /** Within that part */
  positionSeconds: number
}
