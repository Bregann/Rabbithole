export type PlaySourceKind = 'album' | 'playlist' | 'artist' | 'liked' | 'search' | 'shuffle' | 'queue' | 'radio' | 'genre' | 'years' | 'suggestions' | 'podcast' | 'audiobook'

/** Where the queue came from, for "Playing from" labels and playlist plays */
export interface PlaySource {
  kind: PlaySourceKind
  id: string | null
  name: string
}
