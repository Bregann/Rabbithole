export interface MutationOptions<TInput, TOutput> {
  url: string | ((_input: TInput) => string)
  /** Every query starting with one of these keys is refetched after a success */
  invalidateQueries: string[][]
  successMessage?: string
  /** Shown when the API fails without a ProblemDetails message */
  errorMessage?: string
  onError?: (_error: Error) => void
  onSuccess?: (_data: TOutput | undefined, _input: TInput) => void
}
