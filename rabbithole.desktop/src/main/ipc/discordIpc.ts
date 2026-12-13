import { ipcMain, IpcMainInvokeEvent, WebContents } from 'electron'
import { DiscordNowPlaying, IpcChannels } from '../../shared/bridgeTypes'
import { setDiscordNowPlaying, stopDiscordPresence } from '../discord/discordPresence'
import { assertTrustedSender } from './trustedSender'

// A Discord application id is a snowflake: a long number
const CLIENT_ID = /^\d{15,25}$/
// Discord only takes short image links (and fetches them itself, so only https)
const MAX_IMAGE_URL = 256

const watched = new WeakSet<WebContents>()

/** Clears the song when the page that set it reloads or closes, so it doesn't stay up with nothing playing */
const stopWhenPageGoes = (event: IpcMainInvokeEvent) => {
  const contents = event.sender

  if (!watched.has(contents)) {
    watched.add(contents)
    contents.on('did-navigate', stopDiscordPresence)
    contents.once('destroyed', stopDiscordPresence)
  }
}

const text = (value: unknown) => (typeof value === 'string' ? value : '')

const coverUrl = (value: unknown): string | null => {
  if (typeof value !== 'string' || value.length > MAX_IMAGE_URL) {
    return null
  }

  try {
    return new URL(value).protocol === 'https:' ? value : null
  } catch {
    return null
  }
}

/** The page's song, checked: it comes from a web page, so nothing is trusted to be the right shape */
const readNowPlaying = (value: unknown): DiscordNowPlaying | null => {
  if (value === null || typeof value !== 'object') {
    return null
  }

  const song = value as Record<string, unknown>
  const startedAt = Number(song.startedAt)
  const endsAt = Number(song.endsAt)

  if (text(song.title).trim() === '' || !Number.isFinite(startedAt) || !Number.isFinite(endsAt) || endsAt <= startedAt) {
    return null
  }

  return {
    title: text(song.title),
    artist: text(song.artist) || 'Unknown artist',
    album: text(song.album) || 'Unknown album',
    coverArtUrl: coverUrl(song.coverArtUrl),
    startedAt,
    endsAt,
  }
}

/** Discord Rich Presence for the page: the song it's playing, shown on the user's Discord profile */
export function registerDiscordIpc() {
  ipcMain.handle(IpcChannels.DiscordSetNowPlaying, (event, clientId: unknown, nowPlaying: unknown) => {
    assertTrustedSender(event)
    stopWhenPageGoes(event)

    if (clientId === null) {
      stopDiscordPresence()
      return
    }

    if (typeof clientId !== 'string' || !CLIENT_ID.test(clientId)) {
      throw new Error('That isn\'t a Discord application id')
    }

    setDiscordNowPlaying(clientId, readNowPlaying(nowPlaying))
  })
}
