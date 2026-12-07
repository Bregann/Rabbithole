import { usePlayer } from '@/context/playerContext'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { SetFavouriteRequest } from '@/interfaces/api/library/SetFavouriteRequest'

/** Hearts a song everywhere at once: the player updates straight away, lists refetch after the server agrees */
export function useToggleFavourite() {
  const { setSongFavourite } = usePlayer()
  const mutation = useMutationPost<SetFavouriteRequest, void>({
    url: '/api/Library/SetFavourite',
    invalidateQueries: [[QueryKeys.Album], [QueryKeys.Artist], [QueryKeys.LikedSongs], [QueryKeys.Playlist], [QueryKeys.Search], [QueryKeys.Home], [QueryKeys.MadeForYouPlaylist]],
  })

  return (song: { id: string, isFavourite: boolean }) => {
    setSongFavourite(song.id, !song.isFavourite)
    mutation.mutate({ id: song.id, isFavourite: !song.isFavourite }, {
      onError: () => setSongFavourite(song.id, song.isFavourite),
    })
  }
}
