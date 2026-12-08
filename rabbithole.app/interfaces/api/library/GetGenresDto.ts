export interface GetGenresDto {
  /** Biggest first */
  genres: GenreItem[]
}

export interface GenreItem {
  name: string
  songCount: number
  albumCount: number
}
