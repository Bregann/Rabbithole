export interface GetSongLevelsDto {
  /** The songs that have been checked. Any others asked for aren't known yet */
  levels: SongLevelItem[]
}

export interface SongLevelItem {
  songId: string
  /** Average loudness in LUFS. Null when it couldn't be measured, so the song plays as it is */
  loudnessLufs: number | null
}
