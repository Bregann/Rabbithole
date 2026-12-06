/** UPnP times are H:MM:SS (optionally with .fraction); "NOT_IMPLEMENTED" and friends become 0 */
export const fromUpnpTime = (value: string): number => {
  const match = /^(\d+):(\d{1,2}):(\d{1,2}(?:\.\d+)?)$/.exec(value.trim())
  return match === null ? 0 : Number(match[1]) * 3600 + Number(match[2]) * 60 + Number(match[3])
}

export const toUpnpTime = (seconds: number): string => {
  const whole = Math.max(0, Math.floor(seconds))
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${Math.floor(whole / 3600)}:${pad(Math.floor((whole % 3600) / 60))}:${pad(whole % 60)}`
}
