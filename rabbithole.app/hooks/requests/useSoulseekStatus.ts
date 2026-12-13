import { QueryKeys } from '@/helpers/api/QueryKeys'
import { soulseekStatusQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { useQuery } from '@tanstack/react-query'

/** slskd's connection to Soulseek, checked every few seconds while shown, and a way to reconnect it */
export function useSoulseekStatus(enabled: boolean) {
  const status = useQuery({ ...soulseekStatusQuery(), enabled })

  const reconnect = useMutationPost<void, void>({
    url: '/api/Soulseek/Reconnect',
    invalidateQueries: [[QueryKeys.SoulseekStatus], [QueryKeys.Releases]],
    successMessage: 'Asked slskd to reconnect',
  })

  return {
    status: status.data,
    reconnecting: reconnect.isPending,
    reconnect: () => reconnect.mutate(),
  }
}
