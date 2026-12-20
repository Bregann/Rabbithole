import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetPodcastDto } from '@/interfaces/api/podcasts/GetPodcastDto'
import { GetPodcastsDto } from '@/interfaces/api/podcasts/GetPodcastsDto'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { PendingSpokenProgress } from '@/interfaces/downloads/PendingSpokenProgress'

/**
 * A page's data with the places the listener reached that the server hasn't been told about yet (listened to
 * offline), so the page shows, and Resume starts from, where they really are
 */

type Pending = Record<string, PendingSpokenProgress>

/** The book resumes from the part listened to last, wherever that was */
export const withPendingAudiobookProgress = (book: GetAudiobookDto, pending: Pending): GetAudiobookDto => {
  let index = -1

  book.parts.forEach((part, partIndex) => {
    const place = pending[part.id]

    if (place !== undefined && (index === -1 || place.savedAt > pending[book.parts[index].id].savedAt)) {
      index = partIndex
    }
  })

  if (index === -1) {
    return book
  }

  const place = pending[book.parts[index].id]
  const before = book.parts.slice(0, index).reduce((total, part) => total + part.durationSeconds, 0)

  return {
    ...book,
    resumePartId: book.parts[index].id,
    resumePositionSeconds: place.positionSeconds,
    listenedSeconds: Math.min(book.durationSeconds, before + place.positionSeconds),
  }
}

export const withPendingEpisodeProgress = (episode: PodcastEpisodeItem, pending: Pending): PodcastEpisodeItem => {
  const place = pending[episode.id]
  return place === undefined ? episode : { ...episode, positionSeconds: place.positionSeconds }
}

export const withPendingPodcastProgress = (podcast: GetPodcastDto, pending: Pending): GetPodcastDto =>
  ({ ...podcast, episodes: podcast.episodes.map((episode) => withPendingEpisodeProgress(episode, pending)) })

export const withPendingPodcastsProgress = (podcasts: GetPodcastsDto, pending: Pending): GetPodcastsDto => ({
  ...podcasts,
  inProgress: podcasts.inProgress.map((episode) => withPendingEpisodeProgress(episode, pending)),
  latest: podcasts.latest.map((episode) => withPendingEpisodeProgress(episode, pending)),
})
