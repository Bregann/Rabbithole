/** What the server has set up beyond Navidrome and ListenBrainz */
export interface GetDiscoverFeaturesDto {
  graphEnabled: boolean
  requestsEnabled: boolean
  soulseekStatusEnabled: boolean
  /** The YouTube download folder is set up: pasting YouTube links on the Requests page */
  youTubeEnabled: boolean
}
