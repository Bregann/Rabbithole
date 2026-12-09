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

/** "S2 E14", "E14", or null when the feed doesn't number its episodes */
export const formatEpisodeNumber = (episode: PodcastEpisodeItem): string | null => {
  if (episode.episodeNumber === null) {
    return null
  }

  return episode.seasonNumber !== null ? `S${episode.seasonNumber} E${episode.episodeNumber}` : `E${episode.episodeNumber}`
}

/** "7 DEC · S2 E14", with the podcast's name in lists across podcasts */
export const episodeKicker = (episode: PodcastEpisodeItem, showPodcast: boolean): string =>
  [formatEpisodeDate(episode.publishedAt), formatEpisodeNumber(episode), showPodcast ? episode.podcastTitle.toUpperCase() : null]
    .filter((part) => part !== null)
    .join(' · ')

export type EpisodeFilter = 'all' | 'unplayed' | 'played'

export const episodeFilters: { filter: EpisodeFilter, label: string }[] = [
  { filter: 'all', label: 'All' },
  { filter: 'unplayed', label: 'Unplayed' },
  { filter: 'played', label: 'Played' },
]

export const filterEpisodes = (episodes: PodcastEpisodeItem[], filter: EpisodeFilter): PodcastEpisodeItem[] => {
  if (filter === 'all') {
    return episodes
  }

  return episodes.filter((episode) => episode.isPlayed === (filter === 'played'))
}

export const emptyFilterMessage: Record<EpisodeFilter, string> = {
  all: "This podcast's feed has no episodes yet.",
  unplayed: "You've played every episode.",
  played: "You haven't played any episodes yet.",
}

export type EpisodeSort = 'newest' | 'oldest' | 'numberAscending' | 'numberDescending'

export const episodeSortLabels: Record<EpisodeSort, string> = {
  newest: 'NEWEST FIRST',
  oldest: 'OLDEST FIRST',
  numberAscending: 'EPISODE 1 FIRST',
  numberDescending: 'HIGHEST EPISODE FIRST',
}

/** Whether the feed numbers any of its episodes, so sorting by number means something */
export const hasEpisodeNumbers = (episodes: PodcastEpisodeItem[]): boolean => episodes.some((episode) => episode.episodeNumber !== null)

/** The sorts this podcast offers, in the order the sort button steps through them */
export const episodeSorts = (numbered: boolean): EpisodeSort[] =>
  numbered ? ['newest', 'oldest', 'numberAscending', 'numberDescending'] : ['newest', 'oldest']

export const nextEpisodeSort = (sort: EpisodeSort, numbered: boolean): EpisodeSort => {
  const sorts = episodeSorts(numbered)
  return sorts[(sorts.indexOf(sort) + 1) % sorts.length]
}

const byDate = (a: PodcastEpisodeItem, b: PodcastEpisodeItem): number => Date.parse(a.publishedAt) - Date.parse(b.publishedAt)

/** By season then episode number; episodes with no number (trailers, bonus episodes) go last, oldest first */
const byNumber = (direction: 1 | -1) => (a: PodcastEpisodeItem, b: PodcastEpisodeItem): number => {
  if (a.episodeNumber === null || b.episodeNumber === null) {
    return a.episodeNumber === b.episodeNumber ? byDate(a, b) : a.episodeNumber === null ? 1 : -1
  }

  const bySeason = (a.seasonNumber ?? 0) - (b.seasonNumber ?? 0)
  return direction * (bySeason !== 0 ? bySeason : a.episodeNumber - b.episodeNumber || byDate(a, b))
}

/** A sorted copy; the API sends episodes newest first */
export const sortEpisodes = (episodes: PodcastEpisodeItem[], sort: EpisodeSort): PodcastEpisodeItem[] => {
  switch (sort) {
    case 'newest':
      return [...episodes].sort((a, b) => byDate(b, a))
    case 'oldest':
      return [...episodes].sort(byDate)
    case 'numberAscending':
      return [...episodes].sort(byNumber(1))
    case 'numberDescending':
      return [...episodes].sort(byNumber(-1))
  }
}

/** What to queue when an episode is played from a list: it, then the unplayed episodes below it */
export const episodeQueue = (episode: PodcastEpisodeItem, list: PodcastEpisodeItem[]): PodcastEpisodeItem[] => {
  const index = list.findIndex((item) => item.id === episode.id)
  return [episode, ...list.slice(index + 1).filter((item) => !item.isPlayed)]
}

/** "12 EPISODES · 3 UNPLAYED" */
export const podcastMeta = (episodes: PodcastEpisodeItem[]): string =>
  `${pluralise(episodes.length, 'EPISODE')} · ${unplayedLabel(episodes.filter((episode) => !episode.isPlayed).length)}`
