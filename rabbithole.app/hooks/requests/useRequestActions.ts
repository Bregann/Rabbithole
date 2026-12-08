import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { RequestAlbumDto } from '@/interfaces/api/requests/RequestAlbumDto'
import { RequestAlbumRequest } from '@/interfaces/api/requests/RequestAlbumRequest'
import { RequestArtistDto } from '@/interfaces/api/requests/RequestArtistDto'
import { RequestArtistRequest } from '@/interfaces/api/requests/RequestArtistRequest'
import { useRouter } from 'expo-router'

const invalidated = [[QueryKeys.Requests], [QueryKeys.RequestSearch], [QueryKeys.RequestArtist]]

/** An album from a request search or a Lidarr artist's page */
interface AlbumToRequest {
  foreignAlbumId: string
  title: string
}

/**
 * Requesting an album or artist from Lidarr's search results or an artist's page. "Choose release" adds the album
 * without searching and opens the interactive search for it. `onLeave` runs before going to another screen (the
 * request modal closes itself).
 */
export function useRequestActions(onLeave?: () => void) {
  const router = useRouter()

  const requestAlbum = useMutationPost<RequestAlbumRequest, RequestAlbumDto>({
    url: '/api/Requests/RequestAlbum',
    invalidateQueries: invalidated,
    onSuccess: (created, input) => {
      if (input.searchAutomatically) {
        return
      }

      onLeave?.()

      if (created !== undefined) {
        router.push({ pathname: '/releases/[id]', params: { id: String(created.requestId) } })
      }
    },
  })

  const requestArtist = useMutationPost<RequestArtistRequest, RequestArtistDto>({
    url: '/api/Requests/RequestArtist',
    invalidateQueries: invalidated,
    successMessage: 'Requested. Lidarr is looking for their monitored albums',
  })

  const pendingId = requestAlbum.isPending
    ? requestAlbum.variables?.foreignAlbumId ?? null
    : requestArtist.isPending ? requestArtist.variables?.foreignArtistId ?? null : null

  const open = (navigate: () => void) => {
    onLeave?.()
    navigate()
  }

  return {
    pendingId,
    onRequestAlbum: (album: AlbumToRequest) => requestAlbum.mutate(
      { foreignAlbumId: album.foreignAlbumId, searchAutomatically: true },
      { onSuccess: () => notificationHelper.success(`Requested ${album.title}. Lidarr is looking for it`) },
    ),
    onChooseRelease: (album: AlbumToRequest) => requestAlbum.mutate({ foreignAlbumId: album.foreignAlbumId, searchAutomatically: false }),
    onRequestArtist: (foreignArtistId: string) => requestArtist.mutate({ foreignArtistId }),
    onOpenArtist: (foreignArtistId: string) => open(() => router.push({ pathname: '/request-artist/[id]', params: { id: foreignArtistId } })),
    onOpenReleases: (requestId: number) => open(() => router.push({ pathname: '/releases/[id]', params: { id: String(requestId) } })),
    onOpenLibraryAlbum: (albumId: string) => open(() => router.push({ pathname: '/album/[id]', params: { id: albumId } })),
    onOpenLibraryArtist: (artistId: string) => open(() => router.push({ pathname: '/artist/[id]', params: { id: artistId } })),
  }
}
