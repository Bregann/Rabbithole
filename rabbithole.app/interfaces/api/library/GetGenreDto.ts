export interface GetGenreDto {
  /** As Navidrome spells it, which may differ in case from what was asked for */
  name: string
  songCount: number
  albumCount: number
}
