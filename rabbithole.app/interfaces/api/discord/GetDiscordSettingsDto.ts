export interface GetDiscordSettingsDto {
  /** The Discord application to show what's playing as. Null when the server hasn't set one up */
  clientId: string | null
}
