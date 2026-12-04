import { authApiClient } from '@/helpers/apiClient'
import { notificationHelper } from '@/helpers/notificationHelper'
import { useMutation, useQueryClient } from '@tanstack/react-query'

interface MutationDeleteOptions<TInput, TOutput> {
  url: string | ((_input: TInput) => string)
  /** Every query starting with one of these keys is refetched after a success */
  invalidateQueries: string[][]
  successMessage?: string
  errorMessage?: string
  onError?: (_error: Error) => void
  onSuccess?: (_data: TOutput | undefined, _input: TInput) => void
}

export function useMutationDelete<TInput, TOutput>(options: MutationDeleteOptions<TInput, TOutput>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (input: TInput) => {
      const url = typeof options.url === 'function' ? options.url(input) : options.url
      const res = await authApiClient.delete<TOutput>(url, { data: input })

      if (res.status >= 400) {
        // ProblemDetails.detail is always safe to show (see ResultExtensions)
        const detail = (res.data as { detail?: string } | undefined)?.detail
        throw new Error(detail ?? options.errorMessage ?? 'Something went wrong')
      }

      return res.data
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
