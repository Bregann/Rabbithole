import { MenuAnchor } from '@/interfaces/MenuAnchor'

export type CollectionKind = 'album' | 'playlist' | 'artist'

/** An album, playlist or artist that actions (play, queue, add to playlist) can be opened on */
export interface CollectionRef {
  kind: CollectionKind
  id: string
  name: string
  /** Shown under the name in the sheet's header */
  subtitle: string
  coverArtId: string | null
  /** Albums only: offers "Go to artist" */
  artistId?: string | null
  /** Right-click position: the desktop opens the actions as a small menu there */
  anchor?: MenuAnchor | null
}
