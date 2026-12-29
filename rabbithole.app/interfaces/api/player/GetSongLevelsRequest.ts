export interface GetSongLevelsRequest {
  songIds: string[]
  /** Measure the ones that aren't known yet straight away, for songs about to play */
  measureMissing: boolean
}
