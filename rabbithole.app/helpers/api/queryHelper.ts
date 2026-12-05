import { authApiClient } from '@/helpers/api/apiClient'
import { throwIfFailed } from '@/helpers/api/apiError'

/** GET for useQuery: resolves with the body, or throws an ApiError so the query shows its error state */
export const getData = async <T>(url: string, params?: Record<string, string | number>): Promise<T> => {
  const response = await authApiClient.get<T>(url, { params })
  throwIfFailed(response)
  return response.data
}
