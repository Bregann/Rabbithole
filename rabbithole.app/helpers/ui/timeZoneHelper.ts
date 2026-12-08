/** The device's IANA time zone ("Europe/London"), so the wrap-up counts days and years as the listener lives them; UTC if it can't tell */
export const deviceTimeZone = (): string => {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'
  } catch {
    return 'UTC'
  }
}
