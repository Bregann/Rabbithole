export interface SaveAudiobookProgressRequest {
  /** The part playing, as its media id (bookpart-40) */
  partId: string
  /** Within that part */
  positionSeconds: number
  /** When the place was reached, for one kept offline and sent later (ignored if the place has moved on since); null when sent as it's reached */
  listenedAt?: string | null
}
