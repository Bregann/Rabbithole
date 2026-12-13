import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { looksLikeYouTubeLink } from '@/helpers/ui/youTubeHelper'
import { DownloadYouTubeDto } from '@/interfaces/api/requests/DownloadYouTubeDto'
import { DownloadYouTubeRequest } from '@/interfaces/api/requests/DownloadYouTubeRequest'
import { useState } from 'react'

/** The YouTube box on the Requests page: the pasted link and downloading it (which clears the box) */
export function useYouTubeLink() {
  const [text, setText] = useState('')
  const url = text.trim()
  const isLink = looksLikeYouTubeLink(url)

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
    canDownload: isLink,
    downloading: download.isPending,
    startDownload: () => download.mutate({ url }),
  }
}
