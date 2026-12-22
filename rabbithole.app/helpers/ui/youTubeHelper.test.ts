import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { describe, expect, it } from 'vitest'
import { newlySavedDownloads, youTubeStatusLabel } from './youTubeHelper'

const download = (id: number, status: YouTubeDownloadItem['status'], progress: number | null = null): YouTubeDownloadItem => ({
  id,
  url: 'https://youtu.be/abc',
  title: 'Harbour Lights',
  channel: null,
  thumbnailUrl: null,
  itemCount: 1,
  status,
  progress,
  message: null,
  requestedAt: '2026-12-22T11:00:00Z',
  finishedAt: null,
})

describe('YouTube downloads', () => {
  it('say when they are saved and being added to the library', () => {
    expect(youTubeStatusLabel(download(1, 'Downloading', 0.42))).toBe('DOWNLOADING · 42%')
    expect(youTubeStatusLabel(download(1, 'Downloading', 1))).toBe('ADDING TO LIBRARY')
    expect(youTubeStatusLabel(download(1, 'Done', 1))).toBe('SAVED')
  })

  it('are newly saved only when they were going last time', () => {
    const before = [download(1, 'Downloading'), download(2, 'Queued'), download(3, 'Downloading'), download(4, 'Done')]
    const now = [download(1, 'Done'), download(2, 'Failed'), download(3, 'Downloading'), download(4, 'Done'), download(5, 'Done')]
    expect(newlySavedDownloads(before, now).map((item) => item.id)).toEqual([1])
  })
})
