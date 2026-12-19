import { describe, expect, it } from 'vitest'
import type { SongItem } from '../interfaces/api/shared/SongItem'
import type { PlaySource, PlaySourceKind } from '../interfaces/player/PlaySource'
import { recentPlayFor } from './recentPlay'

const song = (id: string, kind: SongItem['kind'] = 'Song'): SongItem => ({
  id, title: id, artistName: 'Artist', artistId: null, albumName: 'Album', albumId: null, podcastId: null, audiobookId: null,
  coverArtId: null, contentType: null, durationSeconds: 200, trackNumber: null, isFavourite: false, playCount: 0, kind,
})
const source = (kind: PlaySourceKind, id: string | null = 'x'): PlaySource => ({ kind, id, name: 'Name' })
const songs = [song('s-1'), song('s-2')]

describe('recentPlayFor', () => {
  it('records the album, playlist, artist or radio that was started', () => {
    expect(recentPlayFor(source('album', 'al-1'), songs, 1)).toEqual({ kind: 'Album', id: 'al-1' })
    expect(recentPlayFor(source('playlist', 'pl-1'), songs, 0)).toEqual({ kind: 'Playlist', id: 'pl-1' })
    expect(recentPlayFor(source('artist', 'ar-1'), songs, 0)).toEqual({ kind: 'Artist', id: 'ar-1' })
    expect(recentPlayFor(source('radio', 'song:s-1'), songs, 0)).toEqual({ kind: 'Radio', id: 'song:s-1' })
  })

  it('records the song itself when it was picked from a list of songs', () => {
    for (const kind of ['search', 'liked', 'genre', 'years', 'suggestions', 'recent'] as PlaySourceKind[]) {
      expect(recentPlayFor(source(kind, null), songs, 1)).toEqual({ kind: 'Song', id: 's-2' })
    }
  })

  it('records nothing for what the user didn\'t choose or isn\'t music', () => {
    expect(recentPlayFor(source('shuffle', null), songs, 0)).toBeNull()
    expect(recentPlayFor(source('queue', null), songs, 0)).toBeNull()
    expect(recentPlayFor(source('podcast', '4'), [song('episode-4', 'Episode')], 0)).toBeNull()
    expect(recentPlayFor(source('station', 'Library:'), [song('hostclip-1', 'HostClip'), ...songs], 0)).toBeNull()
    expect(recentPlayFor(source('search', null), [song('bookpart-2', 'AudiobookPart')], 0)).toBeNull()
    expect(recentPlayFor(source('album', null), songs, 0)).toBeNull()
  })
})
