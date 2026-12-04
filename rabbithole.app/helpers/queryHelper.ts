import { authApiClient } from '@/helpers/apiClient'

/** A failed API call, carrying ProblemDetails.detail (always safe to show) */
export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** GET for useQuery: resolves with the body, or throws so the query shows its error state */
export const getData = async <T>(url: string, params?: Record<string, string | number>): Promise<T> => {
  const response = await authApiClient.get<T>(url, { params })

  if (response.status >= 400) {
    const detail = (response.data as { detail?: string } | undefined)?.detail
    throw new ApiError(response.status, detail ?? 'Something went wrong')
  }

  return response.data
}
