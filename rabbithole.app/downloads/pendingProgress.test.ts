import { GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { GetPodcastsDto } from '@/interfaces/api/podcasts/GetPodcastsDto'
import { PodcastEpisodeItem } from '@/interfaces/api/shared/PodcastEpisodeItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { describe, expect, it } from 'vitest'
import { withPendingAudiobookProgress, withPendingEpisodeProgress, withPendingPodcastsProgress } from './pendingProgress'

const part = (id: string, durationSeconds: number): SongItem => ({
  id,
  title: id,
  artistName: 'Author',
  artistId: null,
  albumName: 'Book',
  albumId: null,
  podcastId: null,
  audiobookId: 1,
  coverArtId: null,
  contentType: 'audio/mp4',
  durationSeconds,
  trackNumber: null,
  isFavourite: false,
  playCount: 0,
  kind: 'AudiobookPart',
})

const book: GetAudiobookDto = {
  id: 1,
  title: 'Book',
  author: 'Author',
  narrator: null,
  description: null,
  year: null,
  coverArtId: null,
  durationSeconds: 3000,
  listenedSeconds: 100,
  isFinished: false,
  resumePartId: 'bookpart-1',
  resumePositionSeconds: 100,
  parts: [part('bookpart-1', 1000), part('bookpart-2', 1000), part('bookpart-3', 1000)],
  chapters: [],
}

const episode = (id: string, positionSeconds = 0): PodcastEpisodeItem => ({
  id,
  podcastId: 3,
  podcastTitle: 'Show',
  title: id,
  summary: null,
  publishedAt: '2026-12-01T00:00:00Z',
  durationSeconds: 1800,
  coverArtId: 'podcast-3',
  contentType: 'audio/mpeg',
  seasonNumber: null,
  episodeNumber: null,
  positionSeconds,
  isPlayed: false,
})

describe('audiobook places kept on the device', () => {
  it('leaves the book as it is with nothing kept', () => {
    expect(withPendingAudiobookProgress(book, {})).toBe(book)
  })

  it('resumes from the part listened to last, and counts the parts before it', () => {
    const result = withPendingAudiobookProgress(book, {
      'bookpart-1': { kind: 'AudiobookPart', positionSeconds: 990, savedAt: 1 },
      'bookpart-2': { kind: 'AudiobookPart', positionSeconds: 250, savedAt: 2 },
    })

    expect(result.resumePartId).toBe('bookpart-2')
    expect(result.resumePositionSeconds).toBe(250)
    expect(result.listenedSeconds).toBe(1250)
  })

  it('ignores places in other books', () => {
    expect(withPendingAudiobookProgress(book, { 'bookpart-99': { kind: 'AudiobookPart', positionSeconds: 5, savedAt: 1 } })).toBe(book)
  })
})

describe('episode places kept on the device', () => {
  it('replaces the server place with the kept one', () => {
    const result = withPendingEpisodeProgress(episode('episode-1', 60), { 'episode-1': { kind: 'Episode', positionSeconds: 600, savedAt: 1 } })
    expect(result.positionSeconds).toBe(600)
  })

  it('applies to both lists on the podcasts page', () => {
    const podcasts: GetPodcastsDto = { canSearch: true, podcasts: [], inProgress: [episode('episode-1', 60)], latest: [episode('episode-1', 60), episode('episode-2')] }
    const result = withPendingPodcastsProgress(podcasts, { 'episode-1': { kind: 'Episode', positionSeconds: 900, savedAt: 1 } })

    expect(result.inProgress[0].positionSeconds).toBe(900)
    expect(result.latest.map((item) => item.positionSeconds)).toEqual([900, 0])
  })
})
