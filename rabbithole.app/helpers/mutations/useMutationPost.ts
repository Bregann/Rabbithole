import { useApiMutation } from '@/helpers/mutations/useApiMutation'
import { MutationOptions } from '@/interfaces/MutationOptions'

export function useMutationPost<TInput, TOutput>(options: MutationOptions<TInput, TOutput>) {
  return useApiMutation<TInput, TOutput>('post', options)
}
