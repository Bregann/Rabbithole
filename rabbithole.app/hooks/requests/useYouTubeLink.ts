import { QueryKeys } from '@/helpers/api/QueryKeys'
import { youTubeInfoQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { looksLikeYouTubeLink } from '@/helpers/ui/youTubeHelper'
import { DownloadYouTubeDto } from '@/interfaces/api/requests/DownloadYouTubeDto'
import { DownloadYouTubeRequest } from '@/interfaces/api/requests/DownloadYouTubeRequest'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'

/** The YouTube box on the Requests page: the pasted link, what it is, and downloading it (which clears the box) */
export function useYouTubeLink(enabled: boolean) {
  const [text, setText] = useState('')
  const url = text.trim()
  const isLink = looksLikeYouTubeLink(url)
  const info = useQuery({ ...youTubeInfoQuery(url), enabled: enabled && isLink })

  const download = useMutationPost<DownloadYouTubeRequest, DownloadYouTubeDto>({
    url: '/api/Requests/DownloadYouTube',
    invalidateQueries: [[QueryKeys.YouTubeDownloads]],
    successMessage: 'Downloading. It shows up in your library once Navidrome finds it',
    onSuccess: () => setText(''),
  })

  return {
    text,
    setText,
    /** Something typed that isn't a YouTube link */
    notALink: url.length > 0 && !isLink,
    info,
    downloading: download.isPending,
    startDownload: () => download.mutate({ url }),
  }
}
