import { DiscordNowPlaying } from '../../shared/bridgeTypes'

/** The activity Discord shows on the user's profile, as its SET_ACTIVITY command takes it */
export interface DiscordActivity {
  /** 2 is Listening */
  type: 2
  details: string
  state: string
  timestamps: { start: number, end: number }
  assets: { large_image: string, large_text: string, small_image?: string, small_text?: string }
  instance: false
}

// Discord takes text of 2 to 128 characters
const MIN_TEXT = 2
const MAX_TEXT = 128

// The image the Discord application has under this name (Rich Presence > Art Assets) shows when there's no cover
const LOGO_ASSET = 'rabbithole'

const discordText = (text: string) => {
  const trimmed = text.trim()
  const clipped = trimmed.length > MAX_TEXT ? `${trimmed.slice(0, MAX_TEXT - 1)}…` : trimmed
  // A blank Braille pattern pads a one-letter title: Discord trims ordinary spaces
  return clipped.padEnd(MIN_TEXT, '⠀')
}

/** The song as Discord shows it: title, artist, the cover (with the album when hovered) and a progress bar */
export function toDiscordActivity(nowPlaying: DiscordNowPlaying): DiscordActivity {
  const hasCover = nowPlaying.coverArtUrl !== null

  return {
    type: 2,
    details: discordText(nowPlaying.title),
    state: discordText(nowPlaying.artist),
    timestamps: { start: Math.round(nowPlaying.startedAt), end: Math.round(nowPlaying.endsAt) },
    assets: {
      large_image: nowPlaying.coverArtUrl ?? LOGO_ASSET,
      large_text: discordText(nowPlaying.album),
      ...(hasCover ? { small_image: LOGO_ASSET, small_text: 'Rabbithole' } : {}),
    },
    instance: false,
  }
}
