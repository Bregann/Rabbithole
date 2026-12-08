import { requestSearchQuery, requestsQuery } from '@/helpers/api/queryHelper'
import { allowanceLabel, hasRequestsLeft } from '@/helpers/ui/requestHelper'
import { useRequestActions } from '@/hooks/requests/useRequestActions'
import { useDebouncedValue } from '@/hooks/ui/useDebouncedValue'
import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'

/**
 * The request modal for screens where music turns up that the library doesn't have: open it with a search (an
 * artist's name, or artist and album) and spread `modalProps` on a RequestModal.
 */
export function useRequestModal() {
  const [visible, setVisible] = useState(false)
  const [text, setText] = useState('')
  const query = useDebouncedValue(text.trim(), 350)
  const close = () => setVisible(false)
  const actions = useRequestActions(close)

  const search = useQuery({ ...requestSearchQuery(query), enabled: visible && query.length >= 2 })
  const requests = useQuery({ ...requestsQuery(), enabled: visible, refetchInterval: false })
  const allowance = requests.data
  const canRequest = allowance === undefined || hasRequestsLeft(allowance.weeklyLimit, allowance.usedThisWeek)

  return {
    openRequest: (initialQuery: string) => {
      setText(initialQuery)
      setVisible(true)
    },
    modalProps: {
      visible,
      text,
      onChangeText: setText,
      onClose: close,
      allowance: allowance !== undefined ? allowanceLabel(allowance.weeklyLimit, allowance.usedThisWeek, allowance.nextFreeAt) : null,
      query,
      results: search.data,
      loading: search.isFetching,
      error: search.error,
      canRequest,
      ...actions,
    },
  }
}
