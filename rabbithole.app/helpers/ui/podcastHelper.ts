import { formatCount, formatTotalDuration, pluralise } from '@/helpers/ui/formatHelper'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'

/** Speeds offered for spoken word, slowest first */
export const PLAYBACK_SPEEDS = [0.8, 1, 1.2, 1.5, 1.75, 2]

export const SKIP_BACK_SECONDS = 15
export const SKIP_FORWARD_SECONDS = 30

/** An episode in the shape the queue plays: the podcast stands in for the artist and album */
export const episodeToSong = (episode: PodcastEpisodeItem): SongItem => ({
  id: episode.id,
  title: episode.title,
  artistName: episode.podcastTitle,
  artistId: null,
  albumName: episode.podcastTitle,
  albumId: null,
  podcastId: episode.podcastId,
  coverArtId: episode.coverArtId,
  contentType: episode.contentType,
  durationSeconds: episode.durationSeconds,
  trackNumber: null,
  isFavourite: false,
  playCount: 0,
  kind: 'Episode',
})

export const isEpisode = (song: SongItem | null): boolean => song?.kind === 'Episode'

/** Where to start an episode: where the listener left it, or the start once it's been played */
export const resumeSeconds = (episode: PodcastEpisodeItem): number => (episode.isPlayed ? 0 : episode.positionSeconds)

/** "3 DEC" this year, "3 DEC 2024" before it */
export const formatEpisodeDate = (publishedAt: string, now: Date = new Date()): string => {
  const date = new Date(publishedAt)
  const day = date.getDate()
  const month = date.toLocaleString('en-GB', { month: 'short' }).toUpperCase()

  return date.getFullYear() === now.getFullYear() ? `${day} ${month}` : `${day} ${month} ${date.getFullYear()}`
}

/** "PLAYED", "23 MIN LEFT" or the episode's length */
export const episodeProgressLabel = (episode: PodcastEpisodeItem): string => {
  if (episode.isPlayed) {
    return 'PLAYED'
  }

  if (episode.positionSeconds > 0 && episode.durationSeconds > 0) {
    return `${formatTotalDuration(Math.max(60, episode.durationSeconds - episode.positionSeconds))} LEFT`
  }

  return episode.durationSeconds > 0 ? formatTotalDuration(episode.durationSeconds) : ''
}

/** How far through the episode the listener is, 0 to 1; 0 once played so the bar disappears */
export const episodeProgressFraction = (episode: PodcastEpisodeItem): number => {
  if (episode.isPlayed || episode.durationSeconds <= 0) {
    return 0
  }

  return Math.min(1, episode.positionSeconds / episode.durationSeconds)
}

export const unplayedLabel = (count: number): string => (count === 0 ? 'ALL PLAYED' : `${formatCount(count)} UNPLAYED`)

/** 1 → "1×", 1.5 → "1.5×" */
export const formatSpeed = (speed: number): string => `${speed}×`

export const nextSpeed = (speed: number): number => {
  const next = PLAYBACK_SPEEDS.find((candidate) => candidate > speed + 0.001)
  return next ?? PLAYBACK_SPEEDS[0]
}

/** The newest episode not yet played, for a podcast page's Play button; the newest when they've all been played */
export const latestUnplayed = (episodes: PodcastEpisodeItem[]): PodcastEpisodeItem | null =>
  episodes.find((episode) => !episode.isPlayed) ?? episodes[0] ?? null

/** "12 EPISODES · 3 UNPLAYED" */
export const podcastMeta = (episodes: PodcastEpisodeItem[]): string =>
  `${pluralise(episodes.length, 'EPISODE')} · ${unplayedLabel(episodes.filter((episode) => !episode.isPlayed).length)}`
