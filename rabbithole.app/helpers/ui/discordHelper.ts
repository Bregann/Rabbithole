import { DiscordNowPlaying } from '@/interfaces/desktop/DesktopBridge'
import { SongItem } from '@/interfaces/api/shared/SongItem'

/**
 * The song as Discord's progress bar wants it: when it would have started, had it played straight through to where it
 * is now, and when it ends
 */
export const toDiscordNowPlaying = (song: SongItem, positionSeconds: number, coverArtUrl: string | null, now: number): DiscordNowPlaying => {
  const startedAt = now - positionSeconds * 1000

  return {
    title: song.title,
    artist: song.artistName,
    album: song.albumName,
    coverArtUrl,
    startedAt,
    endsAt: startedAt + Math.max(1, song.durationSeconds) * 1000,
  }
}
