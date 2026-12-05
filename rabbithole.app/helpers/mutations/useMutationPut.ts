import { useApiMutation } from '@/helpers/mutations/useApiMutation'
import { MutationOptions } from '@/interfaces/MutationOptions'

export function useMutationPut<TInput, TOutput>(options: MutationOptions<TInput, TOutput>) {
  return useApiMutation<TInput, TOutput>('put', options)
}
