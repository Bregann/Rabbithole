export interface GetCastLinksDto {
  /** One per requested song, in the same order */
  links: CastLinkItem[]
  /** When the links stop working (UTC ISO string); ask again for songs that play after this */
  expiresAt: string
}

export interface CastLinkItem {
  songId: string
  /** A full URL a speaker can open with no sign-in */
  streamUrl: string
  /** Null when the song has no cover */
  coverArtUrl: string | null
}
