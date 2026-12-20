import { PlaylistSummaryItem } from '@/interfaces/api/shared/PlaylistSummaryItem'
import { describe, expect, it } from 'vitest'
import { isPlaylistSort, nextPlaylistSort, sortPlaylists } from './libraryHelper'

const playlist = (id: string, name: string, overrides: Partial<PlaylistSummaryItem> = {}): PlaylistSummaryItem => ({
  id,
  name,
  coverArtId: null,
  songCount: 10,
  durationSeconds: 600,
  createdAt: null,
  lastPlayedAt: null,
  ...overrides,
})

const ids = (playlists: PlaylistSummaryItem[]) => playlists.map((item) => item.id)

describe('sorting playlists', () => {
  const list = [
    playlist('b', 'beach', { createdAt: '2026-05-01T00:00:00Z', songCount: 30, durationSeconds: 900 }),
    playlist('a', 'Autumn', { createdAt: '2026-01-01T00:00:00Z', lastPlayedAt: '2026-12-01T00:00:00Z', songCount: 5, durationSeconds: 3000 }),
    playlist('c', 'Christmas 10', { lastPlayedAt: '2026-12-19T00:00:00Z' }),
    playlist('d', 'Christmas 9'),
  ]

  it('go A to Z ignoring case, with numbers in order', () => {
    expect(ids(sortPlaylists(list, 'Name'))).toEqual(['a', 'b', 'd', 'c'])
  })

  it('put the newest first, then the ones with no date A to Z', () => {
    expect(ids(sortPlaylists(list, 'RecentlyAdded'))).toEqual(['b', 'a', 'd', 'c'])
  })

  it('put the last played first, then the ones never played A to Z', () => {
    expect(ids(sortPlaylists(list, 'RecentlyPlayed'))).toEqual(['c', 'a', 'b', 'd'])
  })

  it('sort by songs and by length, biggest first', () => {
    expect(ids(sortPlaylists(list, 'MostSongs'))).toEqual(['b', 'd', 'c', 'a'])
    expect(ids(sortPlaylists(list, 'Longest'))).toEqual(['a', 'b', 'd', 'c'])
  })

  it('leave the list it was given alone', () => {
    sortPlaylists(list, 'Name')
    expect(ids(list)).toEqual(['b', 'a', 'c', 'd'])
  })

  it('step through every sort and back to A to Z', () => {
    expect(nextPlaylistSort('Name')).toBe('RecentlyAdded')
    expect(nextPlaylistSort('Longest')).toBe('Name')
    expect(isPlaylistSort('MostSongs')).toBe(true)
    expect(isPlaylistSort('Alphabetical')).toBe(false)
  })
})
