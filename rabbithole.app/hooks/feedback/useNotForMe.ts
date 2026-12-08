import { usePlayer } from '@/context/playerContext'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { BlockArtistRequest } from '@/interfaces/api/feedback/BlockArtistRequest'
import { BlockSongRequest } from '@/interfaces/api/feedback/BlockSongRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'

// Radio and Made for you are worked out on the server, so they refetch without the song or artist
const invalidateQueries = [[QueryKeys.NotForMe], [QueryKeys.Radio], [QueryKeys.MadeForYouPlaylist]]

/**
 * "Not for me" on a song or an artist: radio, shuffle and Discover leave it out from now on, and it comes out of
 * what's left of the queue straight away. Marking the song that's playing skips it.
 */
export function useNotForMe() {
  const { queue, index, removeAt } = usePlayer()

  const blockSong = useMutationPost<BlockSongRequest, void>({
    url: '/api/Feedback/BlockSong',
    invalidateQueries,
    successMessage: 'Not for you: radio and shuffle will leave it out',
  })

  const blockArtist = useMutationPost<BlockArtistRequest, void>({
    url: '/api/Feedback/BlockArtist',
    invalidateQueries,
    successMessage: 'Not for you: radio and shuffle will leave this artist out',
  })

  /** Removes from the end backwards, so the positions still to remove don't move */
  const removeFromQueue = (matches: (_song: SongItem, _position: number) => boolean) => {
    queue
      .map((song, position) => (matches(song, position) ? position : -1))
      .filter((position) => position >= 0)
      .reverse()
      .forEach(removeAt)
  }

  return {
    notForMeSong: (song: SongItem) => {
      blockSong.mutate({ songId: song.id })
      removeFromQueue((queued, position) => position >= index && queued.id === song.id)
    },
    notForMeArtist: (artistId: string) => {
      blockArtist.mutate({ artistId })
      removeFromQueue((queued, position) => position > index && queued.artistId === artistId)
    },
  }
}
