/** What a radio is started from: one song, or an album's or artist's most played songs */
export interface RadioSeed {
  kind: 'song' | 'album' | 'artist'
  id: string
}
