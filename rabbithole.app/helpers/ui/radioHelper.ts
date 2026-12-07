import { PlaySource } from '@/interfaces/player/PlaySource'
import { RadioSeed } from '@/interfaces/radio/RadioSeed'

const seedKinds: RadioSeed['kind'][] = ['song', 'album', 'artist']

/** A route's kind param, checked: anything else in the address isn't a radio */
export const isRadioSeedKind = (kind: string | undefined): kind is RadioSeed['kind'] =>
  kind !== undefined && seedKinds.includes(kind as RadioSeed['kind'])

/** The same source whether the radio is started from a menu or from its page, so both read as the same radio */
export const radioSource = (seed: RadioSeed, name: string): PlaySource => ({ kind: 'radio', id: `${seed.kind}:${seed.id}`, name })

/** What the radio is made from, under its title */
export const radioSubtitle = (kind: RadioSeed['kind']): string => {
  switch (kind) {
    case 'song':
      return 'Songs like this one from your library'
    case 'album':
      return 'Songs like this album from your library'
    case 'artist':
      return 'Songs like this artist from your library'
  }
}
