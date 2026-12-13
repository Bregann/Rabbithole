import { desktopBridge } from '@/cast/desktop/desktopBridge'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { usePlayer, usePlayerProgress } from '@/context/playerContext'
import { discordSettingsQuery, presenceCoverQuery } from '@/helpers/api/queryHelper'
import { toDiscordNowPlaying } from '@/helpers/ui/discordHelper'
import { useQuery } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'

const discord = desktopBridge?.discord ?? null

// Progress arrives a little late, so the start time wobbles; a seek moves it by more than this
const SEEK_TOLERANCE_MS = 2000

/** What Discord was last told, to only tell it again when that changes */
interface Shown {
  clientId: string | null
  songId: string | null
  coverArtUrl: string | null
  startedAt: number
}

/** Whether the desktop app can show what's playing on Discord: only the desktop app, and only builds that know how */
export const canShowOnDiscord = discord !== null

/**
 * Keeps the user's Discord profile showing the song playing, in the desktop app with the setting on: a new song, a
 * pause (which clears it, as Spotify does) or a seek updates it. The desktop app holds back updates Discord would refuse
 */
export function useDiscordPresence() {
  const { discordPresence } = useDeviceSettings()
  const { currentSong, isPlaying, isBuffering } = usePlayer()
  const { position } = usePlayerProgress()
  const enabled = discord !== null && discordPresence
  const { data: settings } = useQuery({ ...discordSettingsQuery(), enabled })
  const clientId = enabled ? settings?.clientId ?? null : null
  const coverArtId = currentSong?.coverArtId ?? null
  const coverWanted = clientId !== null && coverArtId !== null
  const cover = useQuery({ ...presenceCoverQuery(coverArtId ?? ''), enabled: coverWanted })
  const shownRef = useRef<Shown | null>(null)

  useEffect(() => {
    const playing = clientId !== null && currentSong !== null && isPlaying

    // Wait for the cover (a failed one shows the logo), and for a song that's loading to start
    if (discord === null || (coverWanted && cover.isPending) || (playing && isBuffering)) {
      return
    }

    // Never turned on: nothing to clear
    if (shownRef.current === null && clientId === null) {
      return
    }

    const now = Date.now()
    const nowPlaying = playing ? toDiscordNowPlaying(currentSong, position, cover.data?.coverArtUrl ?? null, now) : null
    const next: Shown = {
      clientId,
      songId: nowPlaying !== null ? currentSong?.id ?? null : null,
      coverArtUrl: nowPlaying?.coverArtUrl ?? null,
      startedAt: nowPlaying?.startedAt ?? 0,
    }
    const shown = shownRef.current

    if (
      shown !== null
      && shown.clientId === next.clientId
      && shown.songId === next.songId
      && shown.coverArtUrl === next.coverArtUrl
      && Math.abs(shown.startedAt - next.startedAt) < SEEK_TOLERANCE_MS
    ) {
      return
    }

    shownRef.current = next
    discord.setNowPlaying(clientId, nowPlaying).catch(() => {})
  }, [clientId, currentSong, isPlaying, isBuffering, position, coverWanted, cover.isPending, cover.data])

  // Signing out leaves nothing on Discord
  useEffect(() => () => {
    if (discord !== null && shownRef.current !== null) {
      discord.setNowPlaying(null, null).catch(() => {})
    }
  }, [])
}
