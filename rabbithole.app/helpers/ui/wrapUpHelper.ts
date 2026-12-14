import { formatCount } from '@/helpers/ui/formatHelper'

export const MONTH_LABELS = ['J', 'F', 'M', 'A', 'M', 'J', 'J', 'A', 'S', 'O', 'N', 'D']
export const MONTH_NAMES = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']
export const WEEKDAY_LABELS = ['M', 'T', 'W', 'T', 'F', 'S', 'S']
export const WEEKDAY_NAMES = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']

/** "00", "06", "12", "18" under the hour chart, blank in between so the labels don't crowd */
export const HOUR_LABELS = Array.from({ length: 24 }, (_, hour) => (hour % 6 === 0 ? String(hour).padStart(2, '0') : ''))

/** What the share image is saved as: "rabbithole-wrap-up-2026.png" */
export const wrapUpImageFileName = (year: number): string => `rabbithole-wrap-up-${year}.png`

/** 0 → "midnight", 13 → "1pm" */
export const hourName = (hour: number): string => {
  if (hour === 0) {
    return 'midnight'
  }
  if (hour === 12) {
    return 'noon'
  }
  return hour < 12 ? `${hour}am` : `${hour - 12}pm`
}

/** "midnight to 1am", ... for the hour chart's readout */
export const HOUR_NAMES = Array.from({ length: 24 }, (_, hour) => `${hourName(hour)} to ${hourName((hour + 1) % 24)}`)

/** The index of the biggest value, or null when they're all zero */
export const peakIndex = (values: number[]): number | null => {
  let best: number | null = null
  values.forEach((value, index) => {
    if (value > 0 && (best === null || value > values[best])) {
      best = index
    }
  })
  return best
}

/** The page title: "2025", or "2026 so far" while the year is still going */
export const wrapUpTitle = (year: number, isFinished: boolean): string => (isFinished ? String(year) : `${year} so far`)

/** 125 → "125 MINUTES", 1 → "1 MINUTE" */
export const minutesLabel = (minutes: number): string => `${formatCount(minutes)} MINUTE${minutes === 1 ? '' : 'S'}`

/** 125 → "2 hrs 5 min" for the moments, which read as sentences */
export const listeningTime = (minutes: number): string => {
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60

  if (hours === 0) {
    return `${rest} min`
  }

  const hoursText = `${formatCount(hours)} hr${hours === 1 ? '' : 's'}`
  return rest === 0 ? hoursText : `${hoursText} ${rest} min`
}

/** How the hour chart reads as a sentence: when most of the listening happened */
export const listeningPersona = (hourMinutes: number[]): { title: string, detail: string } | null => {
  const peak = peakIndex(hourMinutes)

  if (peak === null) {
    return null
  }

  const detail = `Your busiest hour was ${hourName(peak)} to ${hourName((peak + 1) % 24)}.`

  if (peak >= 22 || peak < 5) {
    return { title: 'Night owl', detail }
  }
  if (peak < 12) {
    return { title: 'Early riser', detail }
  }
  if (peak < 17) {
    return { title: 'Daytime listener', detail }
  }
  return { title: 'Evening listener', detail }
}

/** "2026-03-14" → "Saturday 14 March", read as a calendar date with no time zone shift */
export const longDate = (date: string): string => {
  const [year, month, day] = date.split('-').map(Number)
  const weekday = (new Date(Date.UTC(year, month - 1, day)).getUTCDay() + 6) % 7
  return `${WEEKDAY_NAMES[weekday]} ${day} ${MONTH_NAMES[month - 1]}`
}

/** "2026-03-14" → "14 Mar" */
export const shortDate = (date: string): string => {
  const [, month, day] = date.split('-').map(Number)
  return `${day} ${MONTH_NAMES[month - 1].slice(0, 3)}`
}

/** A UTC time as the device's local "1 January at 00:12" */
export const localDateTime = (utc: string): string => {
  const time = new Date(utc)
  const hours = String(time.getHours()).padStart(2, '0')
  const minutes = String(time.getMinutes()).padStart(2, '0')
  return `${time.getDate()} ${MONTH_NAMES[time.getMonth()]} at ${hours}:${minutes}`
}

/** "34 PLAYS" under a top song, album or artist, with its rank */
export const rankedPlays = (rank: number, listenCount: number): string => `#${rank} · ${formatCount(listenCount)} PLAY${listenCount === 1 ? '' : 'S'}`

/**
 * The year Home offers a wrap-up for: this year through December, last year through January, nothing the rest of the year
 * (the wrap-up is still in Settings then)
 */
export const wrapUpSeasonYear = (now: Date): number | null => {
  if (now.getMonth() === 11) {
    return now.getFullYear()
  }
  if (now.getMonth() === 0) {
    return now.getFullYear() - 1
  }
  return null
}

/** Why the page is empty: nothing played yet, or ListenBrainz history still on its way */
export const emptyWrapUpMessage = (year: number, importing: boolean): string => (importing
  ? 'Your ListenBrainz history is still coming in. Check back in a few minutes.'
  : `Nothing played in ${year} yet. Songs you listen to in Rabbithole show up here.`)
