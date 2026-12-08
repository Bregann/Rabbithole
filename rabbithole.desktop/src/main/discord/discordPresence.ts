import { DiscordNowPlaying } from '../../shared/bridgeTypes'
import { toDiscordActivity } from './discordActivity'
import { connectToDiscord, DiscordConnection } from './discordConnection'

// Discord allows 5 updates every 20 seconds; anything newer waits and only the latest is sent
const MIN_UPDATE_GAP_MS = 4000
// How often to look for Discord again while there's a song to show and it isn't running
const RETRY_MS = 15000

interface Wanted {
  clientId: string
  nowPlaying: DiscordNowPlaying | null
}

let wanted: Wanted | null = null
let connection: DiscordConnection | null = null
let connecting = false
let retryTimer: NodeJS.Timeout | null = null
let updateTimer: NodeJS.Timeout | null = null
let lastUpdateAt = 0
// What Discord was last sent, so the same song isn't sent again
let shown: string | null = null

const clearTimer = (timer: NodeJS.Timeout | null) => {
  if (timer !== null) {
    clearTimeout(timer)
  }

  return null
}

const sendUpdate = () => {
  updateTimer = clearTimer(updateTimer)

  if (connection === null) {
    return
  }

  const activity = wanted?.nowPlaying ? toDiscordActivity(wanted.nowPlaying) : null
  const json = JSON.stringify(activity)

  if (json === shown) {
    return
  }

  connection.setActivity(activity)
  shown = json
  lastUpdateAt = Date.now()
}

const scheduleUpdate = () => {
  if (updateTimer === null) {
    updateTimer = setTimeout(sendUpdate, Math.max(0, lastUpdateAt + MIN_UPDATE_GAP_MS - Date.now()))
  }
}

const connect = (clientId: string) => {
  connecting = true

  connectToDiscord(clientId, () => {
    connection = null
    shown = null

    if (wanted?.nowPlaying) {
      retryLater()
    }
  }).then((opened) => {
    connecting = false

    // The setting changed while connecting
    if (wanted === null || wanted.clientId !== clientId) {
      opened.close()
      refresh()
      return
    }

    connection = opened
    scheduleUpdate()
  }).catch(() => {
    connecting = false
    retryLater()
  })
}

const retryLater = () => {
  if (retryTimer === null && wanted?.nowPlaying) {
    retryTimer = setTimeout(() => {
      retryTimer = null
      refresh()
    }, RETRY_MS)
  }
}

const refresh = () => {
  if (connection !== null && connection.clientId !== wanted?.clientId) {
    connection.close()
  }

  if (wanted === null) {
    retryTimer = clearTimer(retryTimer)
    updateTimer = clearTimer(updateTimer)
    return
  }

  if (connection !== null) {
    scheduleUpdate()
  } else if (!connecting && retryTimer === null && wanted.nowPlaying !== null) {
    connect(wanted.clientId)
  }
}

/**
 * Shows the song on the user's Discord profile as the given Discord application, or clears it (null). Discord may not
 * be running: the song shows once it is.
 */
export function setDiscordNowPlaying(clientId: string, nowPlaying: DiscordNowPlaying | null) {
  wanted = { clientId, nowPlaying }
  refresh()
}

/** Stops showing anything and lets Discord go: the setting is off, or the page went away */
export function stopDiscordPresence() {
  wanted = null
  refresh()
}
