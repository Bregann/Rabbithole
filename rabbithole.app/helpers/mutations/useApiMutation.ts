import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { MutationOptions } from '@/interfaces/MutationOptions'
import { useMutation, useQueryClient } from '@tanstack/react-query'

type MutationMethod = 'post' | 'put' | 'patch' | 'delete'

/** Shared by useMutationPost / Put / Patch / Delete: sends the input as the body, invalidates, and shows a toast */
export function useApiMutation<TInput, TOutput>(method: MutationMethod, options: MutationOptions<TInput, TOutput>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (input: TInput) => {
      const url = typeof options.url === 'function' ? options.url(input) : options.url
      const response = await authApiClient.request<TOutput>({ method, url, data: input })
      throwIfFailed(response, options.errorMessage)
      return response.data
    },
    onSuccess: (data, input) => {
      options.invalidateQueries.forEach((queryKey) => queryClient.invalidateQueries({ queryKey }))

      if (options.successMessage !== undefined) {
        notificationHelper.success(options.successMessage)
      }

      options.onSuccess?.(data, input)
    },
    onError: (error) => {
      notificationHelper.error(error.message)
      options.onError?.(error)
    },
  })
}
