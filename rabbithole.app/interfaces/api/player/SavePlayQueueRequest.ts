export interface SavePlayQueueRequest {
  songIds: string[]
  currentSongId: string | null
  positionMs: number
}
