import { pluralise } from '@/helpers/ui/formatHelper'

/** "13 SONGS · 2 ALBUMS" */
export const genreMeta = (genre: { songCount: number, albumCount: number }): string =>
  `${pluralise(genre.songCount, 'SONG')} · ${pluralise(genre.albumCount, 'ALBUM')}`
