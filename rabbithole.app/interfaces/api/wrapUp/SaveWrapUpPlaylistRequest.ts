export interface SaveWrapUpPlaylistRequest {
  year: number
  /** The listener's IANA time zone ("Europe/London"), so the year starts at their midnight */
  timeZone: string | null
}
