export interface GetYearsDto {
  /** Newest decade first. Albums with no release year are left out */
  decades: YearsDecadeItem[]
}

export interface YearsDecadeItem {
  /** The decade's first year, e.g. 1990 for the 1990s */
  decade: number
  albumCount: number
  /** Covers of the decade's most played albums */
  coverArtIds: string[]
  /** Only the years that have albums, oldest first */
  years: YearsYearItem[]
}

export interface YearsYearItem {
  year: number
  albumCount: number
}
