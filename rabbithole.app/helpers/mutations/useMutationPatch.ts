import { useApiMutation } from '@/helpers/mutations/useApiMutation'
import { MutationOptions } from '@/interfaces/MutationOptions'

export function useMutationPatch<TInput, TOutput>(options: MutationOptions<TInput, TOutput>) {
  return useApiMutation<TInput, TOutput>('patch', options)
}
