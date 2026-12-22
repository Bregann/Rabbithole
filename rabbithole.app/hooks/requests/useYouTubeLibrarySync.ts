import { QueryKeys } from '@/helpers/api/QueryKeys'
import { youTubeDownloadsQuery } from '@/helpers/api/queryHelper'
import { isYouTubeDownloadActive, newlySavedDownloads } from '@/helpers/ui/youTubeHelper'
import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef } from 'react'

// Everything that lists the library, starting with Home's Recently added
const LIBRARY_QUERIES = [QueryKeys.Home, QueryKeys.Albums, QueryKeys.Album, QueryKeys.Artists, QueryKeys.Artist, QueryKeys.Genres, QueryKeys.Years, QueryKeys.Search]

/**
 * Follows YouTube downloads wherever the user goes in the app, and loads the library's pages again once one is saved and
 * Navidrome has it. Asks the server nothing unless the Requests page has shown a download that's still going.
 */
export function useYouTubeLibrarySync() {
  const queryClient = useQueryClient()
  const previous = useRef<YouTubeDownloadItem[]>([])
  const { data } = useQuery({
    ...youTubeDownloadsQuery(),
    enabled: (query) => query.state.data?.downloads.some(isYouTubeDownloadActive) ?? false,
  })

  useEffect(() => {
    const downloads = data?.downloads ?? []

    if (newlySavedDownloads(previous.current, downloads).length > 0) {
      LIBRARY_QUERIES.forEach((key) => void queryClient.invalidateQueries({ queryKey: [key] }))
    }

    previous.current = downloads
  }, [data, queryClient])
}
