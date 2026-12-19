export type PlaySourceKind = 'album' | 'playlist' | 'artist' | 'liked' | 'search' | 'shuffle' | 'queue' | 'radio' | 'genre' | 'years' | 'suggestions' | 'recent' | 'podcast' | 'audiobook' | 'station'

/** Where the queue came from, for "Playing from" labels and Home's "Recently played" */
export interface PlaySource {
  kind: PlaySourceKind
  id: string | null
  name: string
}
