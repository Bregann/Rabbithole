// Stands in for '@/helpers/api/mediaUrls': covers are drawn here (a background and a glowing circle, like the mock
// library's), so stories need no server. Colours are picked from the id, so a cover looks the same in every story
const hash = (text: string) => [...text].reduce((total, character) => (total * 31 + character.charCodeAt(0)) >>> 0, 7)

export const coverArtUrl = (coverArtId: string, size: number): string => {
  const value = hash(coverArtId)
  const hue = value % 360
  const glowHue = (hue + 140 + (value % 80)) % 360
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 100 100">`
    + `<rect width="100" height="100" fill="hsl(${hue} 35% 18%)"/>`
    + `<circle cx="50" cy="50" r="34" fill="hsl(${glowHue} 45% 35%)" opacity="0.5"/>`
    + `<circle cx="50" cy="50" r="22" fill="hsl(${glowHue} 70% 62%)"/></svg>`
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg)}`
}

export const streamUrl = (songId: string): string => `about:blank#stream-${songId}`

export const previewUrl = (deezerTrackId: number): string => `about:blank#preview-${deezerTrackId}`

export const wrapUpImageUrl = (year: number): string => coverArtUrl(`wrap-up-${year}`, 600)

export const withMediaToken = (url: string): string => url

export const mediaHeaders = (): Record<string, string> | undefined => undefined
