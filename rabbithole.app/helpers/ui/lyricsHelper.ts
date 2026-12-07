import { LyricsSource } from '@/interfaces/api/enums/LyricsSource'
import { LyricsLineItem } from '@/interfaces/api/lyrics/GetLyricsDto'

// Progress only arrives a few times a second, so lines light up a moment early rather than late
const LEAD_MS = 250

/** The synced line being sung at this point in the song: the last one that has started, or -1 before the first */
export const activeLyricsLine = (lines: LyricsLineItem[], positionSeconds: number): number => {
  const positionMs = positionSeconds * 1000 + LEAD_MS
  let low = 0
  let high = lines.length - 1
  let found = -1

  while (low <= high) {
    const middle = Math.floor((low + high) / 2)

    if ((lines[middle].startMs ?? 0) <= positionMs) {
      found = middle
      low = middle + 1
    } else {
      high = middle - 1
    }
  }

  return found
}

export const lyricsSourceLabels: Record<LyricsSource, string> = {
  None: '',
  Navidrome: 'LYRICS FROM NAVIDROME',
  Lrclib: 'LYRICS FROM LRCLIB',
}
