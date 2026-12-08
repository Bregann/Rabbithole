import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { RequestableAlbumItem, RequestableArtistItem } from '@/interfaces/api/requests/SearchRequestablesDto'
import { RequestAlbumDto } from '@/interfaces/api/requests/RequestAlbumDto'
import { RequestAlbumRequest } from '@/interfaces/api/requests/RequestAlbumRequest'
import { RequestArtistDto } from '@/interfaces/api/requests/RequestArtistDto'
import { RequestArtistRequest } from '@/interfaces/api/requests/RequestArtistRequest'
import { useRouter } from 'expo-router'

const invalidated = [[QueryKeys.Requests], [QueryKeys.RequestSearch]]

/**
 * Requesting an album or artist from Lidarr's search results. "Choose release" adds the album without searching and
 * opens the interactive search for it.
 */
export function useRequestActions(onRequested?: () => void) {
  const router = useRouter()

  const requestAlbum = useMutationPost<RequestAlbumRequest, RequestAlbumDto>({
    url: '/api/Requests/RequestAlbum',
    invalidateQueries: invalidated,
    onSuccess: (created, input) => {
      if (input.searchAutomatically) {
        return
      }

      onRequested?.()

      if (created !== undefined) {
        router.push({ pathname: '/releases/[id]', params: { id: String(created.requestId) } })
      }
    },
  })

  const requestArtist = useMutationPost<RequestArtistRequest, RequestArtistDto>({
    url: '/api/Requests/RequestArtist',
    invalidateQueries: invalidated,
    successMessage: 'Requested. Lidarr will fetch every album by them',
  })

  const pendingId = requestAlbum.isPending
    ? requestAlbum.variables?.foreignAlbumId ?? null
    : requestArtist.isPending ? requestArtist.variables?.foreignArtistId ?? null : null

  return {
    pendingId,
    onRequestAlbum: (album: RequestableAlbumItem) => requestAlbum.mutate(
      { foreignAlbumId: album.foreignAlbumId, searchAutomatically: true },
      { onSuccess: () => notificationHelper.success(`Requested ${album.title}. Lidarr is looking for it`) },
    ),
    onChooseRelease: (album: RequestableAlbumItem) => requestAlbum.mutate({ foreignAlbumId: album.foreignAlbumId, searchAutomatically: false }),
    onRequestArtist: (artist: RequestableArtistItem) => requestArtist.mutate({ foreignArtistId: artist.foreignArtistId }),
    onOpenLibraryAlbum: (albumId: string) => router.push({ pathname: '/album/[id]', params: { id: albumId } }),
    onOpenLibraryArtist: (artistId: string) => router.push({ pathname: '/artist/[id]', params: { id: artistId } }),
  }
}
