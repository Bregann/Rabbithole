export interface GetAccountSettingsDto {
  listenBrainzUsername: string | null
  /** Radio leaves out live recordings */
  radioSkipsLiveSongs: boolean
}
