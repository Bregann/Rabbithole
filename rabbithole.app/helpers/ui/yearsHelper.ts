import { pluralise } from '@/helpers/ui/formatHelper'
import { YearsDecadeItem } from '@/interfaces/api/library/GetYearsDto'

/** What a /years/[range] page shows: one year ("1998") or a decade ("1990s") */
export interface YearRange {
  kind: 'year' | 'decade'
  fromYear: number
  toYear: number
  /** "1998" or "1990s" */
  label: string
  /** The decade the range sits in, e.g. 1990 */
  decade: number
}

const MIN_YEAR = 1
const MAX_YEAR = 9999

/** 1990 → "1990s" */
export const decadeLabel = (decade: number): string => `${decade}s`

/** The route param for a decade's page; a year's page takes the year itself */
export const decadeParam = (decade: number): string => decadeLabel(decade)

/** Reads a /years/[range] param ("1998" or "1990s"); null when it's neither */
export const parseYearRange = (param: string | undefined): YearRange | null => {
  const decadeMatch = /^(\d{1,4})s$/.exec(param ?? '')

  if (decadeMatch !== null) {
    const decade = Number(decadeMatch[1])
    return decade % 10 === 0 && decade >= 0 && decade + 9 <= MAX_YEAR
      ? { kind: 'decade', fromYear: Math.max(decade, MIN_YEAR), toYear: decade + 9, label: decadeLabel(decade), decade }
      : null
  }

  if (/^\d{1,4}$/.test(param ?? '')) {
    const year = Number(param)
    return year >= MIN_YEAR && year <= MAX_YEAR
      ? { kind: 'year', fromYear: year, toYear: year, label: String(year), decade: Math.floor(year / 10) * 10 }
      : null
  }

  return null
}

/** "12 ALBUMS · 4 YEARS" */
export const decadeMeta = (decade: YearsDecadeItem): string =>
  `${pluralise(decade.albumCount, 'ALBUM')} · ${pluralise(decade.years.length, 'YEAR')}`

/** The album count for a year or decade page, from the years overview; null until it has loaded */
export const yearRangeAlbumCount = (range: YearRange, decades: YearsDecadeItem[] | undefined): number | null => {
  const decade = decades?.find((item) => item.decade === range.decade)

  if (decades === undefined) {
    return null
  }

  if (range.kind === 'decade') {
    return decade?.albumCount ?? 0
  }

  return decade?.years.find((item) => item.year === range.fromYear)?.albumCount ?? 0
}

/** "1 ALBUM · 7 SONGS", with "500+ SONGS" when the songs are a selection */
export const yearRangeMeta = (albumCount: number | null, songCount: number | null, isSample: boolean): string =>
  [
    albumCount !== null ? pluralise(albumCount, 'ALBUM') : null,
    songCount !== null ? (isSample ? `${songCount}+ SONGS` : pluralise(songCount, 'SONG')) : null,
  ].filter((part) => part !== null).join(' · ')
