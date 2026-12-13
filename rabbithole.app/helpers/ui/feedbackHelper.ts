import { NotForMeItem } from '@/interfaces/api/feedback/GetBlockedDto'

/** "Song · Artist name" or "Artist" under each name in the Not for me list */
export const notForMeSubtitle = (item: NotForMeItem): string =>
  item.kind === 'Artist' ? 'Artist' : `Song${item.artistName !== null ? ` · ${item.artistName}` : ''}`

/** Settings' summary of the list */
export const notForMeCountLabel = (count: number): string => {
  if (count === 0) {
    return 'Nothing yet'
  }

  return count === 1 ? '1 song or artist' : `${count} songs and artists`
}
