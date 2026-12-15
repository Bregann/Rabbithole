import type { RecordPlayRequest } from '@/interfaces/api/player/RecordPlayRequest'
import type { SongItem } from '@/interfaces/api/shared/SongItem'
import type { PlaySource } from '@/interfaces/player/PlaySource'

/**
 * What Home's "Recently played" should show for something just started: the album, playlist, artist or radio, or the
 * song itself when it was picked from a list of songs (search, a genre, Liked songs). Null for what isn't music
 * or wasn't chosen (podcasts, audiobooks, the Home shuffle, the queue)
 */
export function recentPlayFor(source: PlaySource, songs: SongItem[], startIndex: number): RecordPlayRequest | null {
  switch (source.kind) {
    case 'album':
      return source.id !== null ? { kind: 'Album', id: source.id } : null
    case 'playlist':
      return source.id !== null ? { kind: 'Playlist', id: source.id } : null
    case 'artist':
      return source.id !== null ? { kind: 'Artist', id: source.id } : null
    case 'radio':
      return source.id !== null ? { kind: 'Radio', id: source.id } : null
    case 'search':
    case 'liked':
    case 'genre':
    case 'years':
    case 'suggestions':
    case 'recent': {
      const song = songs[startIndex]
      return song !== undefined && song.kind === 'Song' ? { kind: 'Song', id: song.id } : null
    }
    default:
      return null
  }
}
