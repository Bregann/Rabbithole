import { CarLink } from '@/interfaces/CarLink'

/** There's no car on the web */
export const carLink: CarLink = {
  link: async () => {},
  setTargetLoudness: async () => {},
  unlink: async () => {},
  onCarConnected: () => () => {},
  handOff: async () => false,
  takeBack: async () => false,
}
