import { requestSearchQuery, requestSongAlbumQuery, requestsQuery } from '@/helpers/api/queryHelper'
import { allowanceLabel, hasRequestsLeft, songAlbumNote } from '@/helpers/ui/requestHelper'
import { useRequestActions } from '@/hooks/requests/useRequestActions'
import { useDebouncedValue } from '@/hooks/ui/useDebouncedValue'
import { SongToRequest } from '@/interfaces/requests/SongToRequest'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'

/**
 * The request modal for screens where music turns up that the library doesn't have: open it with a search (an
 * artist's name) or with a song, which finds the song's album (Lidarr only downloads whole albums). Spread
 * `modalProps` on a RequestModal.
 */
export function useRequestModal() {
  const [visible, setVisible] = useState(false)
  const [text, setText] = useState('')
  // Set while the modal shows a song's album; typing in the search box goes back to a plain search
  const [song, setSong] = useState<SongToRequest | null>(null)
  const query = useDebouncedValue(text.trim(), 350)
  const close = () => setVisible(false)
  const actions = useRequestActions(close)

  const search = useQuery({ ...requestSearchQuery(query), enabled: visible && song === null && query.length >= 2 })
  const songSearch = useQuery({
    ...requestSongAlbumQuery(song ?? { artistName: '', title: '', albumName: null }),
    enabled: visible && song !== null,
  })
  const requests = useQuery({ ...requestsQuery(), enabled: visible, refetchInterval: false })
  const allowance = requests.data
  const canRequest = allowance === undefined || hasRequestsLeft(allowance.weeklyLimit, allowance.usedThisWeek)
  const shownText = song !== null ? songSearch.data?.query ?? song.artistName : text

  return {
    openRequest: (initialQuery: string) => {
      setSong(null)
      setText(initialQuery)
      setVisible(true)
    },
    openSongRequest: (songToRequest: SongToRequest) => {
      setSong(songToRequest)
      setText('')
      setVisible(true)
    },
    modalProps: {
      visible,
      title: song !== null ? 'Get the album' : 'Request music',
      note: song !== null ? songAlbumNote(song.title, songSearch.data?.albumTitle) : null,
      text: shownText,
      onChangeText: (changed: string) => {
        setSong(null)
        setText(changed)
      },
      onClose: close,
      allowance: allowance !== undefined ? allowanceLabel(allowance.weeklyLimit, allowance.usedThisWeek, allowance.nextFreeAt) : null,
      query: song !== null ? shownText : query,
      results: song !== null ? songSearch.data?.results : search.data,
      loading: song !== null ? songSearch.isFetching : search.isFetching,
      error: song !== null ? songSearch.error : search.error,
      canRequest,
      ...actions,
    },
  }
}
