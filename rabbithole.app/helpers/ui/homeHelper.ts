import type { IconName } from '@/components/common/Icon'
import type { RecentlyPlayedKind } from '@/interfaces/api/enums/RecentlyPlayedKind'

export type HomeSection = 'recentlyPlayed' | 'recentlyAdded' | 'madeForYou' | 'onRepeat' | 'topArtists'

/** Home's sections in page order, so the numbers stay 01, 02, 03... whichever ones are showing */
const HOME_SECTION_ORDER: HomeSection[] = ['recentlyPlayed', 'recentlyAdded', 'madeForYou', 'onRepeat', 'topArtists']

/** "01", "02"... for a section, counting only the sections that are showing */
export function homeSectionNumber(section: HomeSection, visible: Set<HomeSection>): string {
  const position = HOME_SECTION_ORDER.filter((s) => visible.has(s)).indexOf(section) + 1
  return String(position).padStart(2, '0')
}

/** The label on a "Recently played" tile saying what it is; albums, the usual case, have none */
export const recentlyPlayedBadge = (kind: RecentlyPlayedKind): string | undefined => {
  switch (kind) {
    case 'Album':
      return undefined
    case 'Playlist':
      return 'PLAYLIST'
    case 'Artist':
      return 'ARTIST'
    case 'Radio':
      return 'RADIO'
    case 'Song':
      return 'SONG'
  }
}

/** Shown when a "Recently played" tile has no cover */
export const recentlyPlayedIcon = (kind: RecentlyPlayedKind): IconName => {
  switch (kind) {
    case 'Album':
    case 'Song':
      return 'disc'
    case 'Playlist':
      return 'playlists'
    case 'Artist':
      return 'person'
    case 'Radio':
      return 'radio'
  }
}

/** A recorded radio's seed, "song:{id}", split into the radio page's kind and id. Null if it isn't one */
export const radioSeedOf = (seed: string): { kind: string, id: string } | null => {
  const separator = seed.indexOf(':')
  return separator > 0 && separator < seed.length - 1 ? { kind: seed.slice(0, separator), id: seed.slice(separator + 1) } : null
}
