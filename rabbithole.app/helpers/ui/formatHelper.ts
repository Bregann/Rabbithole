/** 2431 → "2,431" */
export const formatCount = (count: number): string => count.toLocaleString('en-GB')

/** 84_200_000 → "84 MB", 1_240_000_000 → "1.2 GB" (or "1.24 GB" with two decimals) */
export const formatBytes = (bytes: number, gigabyteDecimals = 1): string => {
  if (bytes >= 1_000_000_000) {
    return `${(bytes / 1_000_000_000).toFixed(gigabyteDecimals)} GB`
  }

  if (bytes >= 1_000_000) {
    return `${Math.round(bytes / 1_000_000)} MB`
  }

  return `${Math.max(1, Math.round(bytes / 1_000))} KB`
}

/** (1, 'SONG') → "1 SONG", (12, 'SONG') → "12 SONGS" */
export const pluralise = (count: number, noun: string): string => `${formatCount(count)} ${noun}${count === 1 ? '' : 'S'}`

/** 245 → "4:05" */
export const formatDuration = (totalSeconds: number): string => {
  const seconds = Math.max(0, Math.floor(totalSeconds))
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  const remainder = String(seconds % 60).padStart(2, '0')

  return hours > 0 ? `${hours}:${String(minutes).padStart(2, '0')}:${remainder}` : `${minutes}:${remainder}`
}

/** 4380 → "1 HR 13 MIN", 2460 → "41 MIN" */
export const formatTotalDuration = (totalSeconds: number): string => {
  const minutes = Math.round(totalSeconds / 60)
  const hours = Math.floor(minutes / 60)

  if (hours === 0) {
    return `${minutes} MIN`
  }

  return minutes % 60 === 0 ? `${hours} HR` : `${hours} HR ${minutes % 60} MIN`
}
