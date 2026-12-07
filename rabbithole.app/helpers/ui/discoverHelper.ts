import { pluralise } from '@/helpers/ui/formatHelper'

/** "Weekly", "Daily" or "Yearly", from the ListenBrainz generator that made the playlist */
export const madeForYouCadence = (kind: string): string => {
  if (kind.startsWith('weekly-')) {
    return 'Weekly'
  }

  if (kind.startsWith('daily-')) {
    return 'Daily'
  }

  return /-of-\d{4}$/.test(kind) ? 'Yearly' : 'Playlist'
}

/** "2026-11-30T06:00:00Z" → "30 Nov" */
export const shortDate = (iso: string): string =>
  new Date(iso).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' })

/** The line under a made-for-you tile: "Weekly · 30 Nov" */
export const madeForYouSubtitle = (kind: string, createdAt: string): string => `${madeForYouCadence(kind)} · ${shortDate(createdAt)}`

/** The short word on a made-for-you cover: EXPLORE, JAMS, DAILY, 2025 */
export const madeForYouCoverLabel = (kind: string): string => {
  const year = /(\d{4})$/.exec(kind)

  if (year !== null) {
    return year[1]
  }

  if (kind === 'weekly-exploration') {
    return 'EXPLORE'
  }

  if (kind === 'daily-jams') {
    return 'DAILY'
  }

  return kind.endsWith('-jams') ? 'JAMS' : 'MIX'
}

/** "12 OF 50 SONGS IN YOUR LIBRARY" */
export const libraryCoverageLabel = (inLibrary: number, total: number): string =>
  `${inLibrary} OF ${pluralise(total, 'SONG')} IN YOUR LIBRARY`

/** "142 PLAYS THIS MONTH" */
export const listensLabel = (count: number): string => `${pluralise(count, 'PLAY')} THIS MONTH`

/** The name a saved copy of the playlist gets in Navidrome: "Weekly Exploration, 30 Nov" */
export const savedPlaylistName = (name: string, createdAt: string): string => `${name}, ${shortDate(createdAt)}`

/** Which ring layout a made-for-you cover gets, so each kind of playlist looks different */
export const madeForYouCoverVariant = (kind: string): number => {
  const known = ['weekly-exploration', 'weekly-jams', 'daily-jams'].indexOf(kind)
  return known >= 0 ? known : 3
}
