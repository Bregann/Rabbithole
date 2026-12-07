export type HomeSection = 'recentlyPlayed' | 'recentlyAdded' | 'madeForYou' | 'onRepeat' | 'topArtists'

/** Home's sections in page order, so the numbers stay 01, 02, 03... whichever ones are showing */
const HOME_SECTION_ORDER: HomeSection[] = ['recentlyPlayed', 'recentlyAdded', 'madeForYou', 'onRepeat', 'topArtists']

/** "01", "02"... for a section, counting only the sections that are showing */
export function homeSectionNumber(section: HomeSection, visible: Set<HomeSection>): string {
  const position = HOME_SECTION_ORDER.filter((s) => visible.has(s)).indexOf(section) + 1
  return String(position).padStart(2, '0')
}
