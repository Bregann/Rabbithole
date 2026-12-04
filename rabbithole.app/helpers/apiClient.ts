import { apiBaseUrl } from '@/helpers/apiBaseUrl'
import { notificationHelper } from '@/helpers/notificationHelper'
import { sessionEvents } from '@/helpers/sessionEvents'
import { sessionTransport } from '@/helpers/sessionTransport'
import axios, { AxiosError } from 'axios'

const TIMEOUT_MS = 20000
const UNREACHABLE_STATUSES = [502, 503, 504]

const authApiClient = axios.create({
  baseURL: apiBaseUrl,
  timeout: TIMEOUT_MS,
  withCredentials: true,
  validateStatus: (status) => status < 500 && status !== 401,
})

const noAuthApiClient = axios.create({
  baseURL: apiBaseUrl,
  timeout: TIMEOUT_MS,
  withCredentials: true,
  validateStatus: (status) => status < 500,
})

// Holds the in-flight refresh so that concurrent 401s all await the same network call
// instead of each spending the (single-use) refresh token
let refreshPromise: Promise<boolean> | null = null
let hasLoggedOut = false
let lastUnreachableNotice = 0

const forceLogout = async (): Promise<void> => {
  hasLoggedOut = true
  await sessionTransport.clear()
  sessionEvents.emitExpired()
}

const performRefresh = async (): Promise<boolean> => {
  try {
    const refreshed = await sessionTransport.refresh(noAuthApiClient)

    if (!refreshed) {
      await forceLogout()
    }

    return refreshed
  } catch {
    await forceLogout()
    return false
  } finally {
    refreshPromise = null
  }
}

/** One notice at a time, however many requests fail together */
const notifyUnreachable = () => {
  const now = Date.now()

  if (now - lastUnreachableNotice > 10000) {
    lastUnreachableNotice = now
    notificationHelper.error("Can't reach Rabbithole. Check your connection and try again")
  }
}

const isUnreachable = (error: AxiosError) =>
  error.code === 'ECONNABORTED' || error.code === 'ERR_NETWORK' || UNREACHABLE_STATUSES.includes(error.response?.status ?? 0)

noAuthApiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    if (isUnreachable(error)) {
      notifyUnreachable()
    }

    return Promise.reject(error)
  }
)

authApiClient.interceptors.request.use((config) => sessionTransport.addAuth(config))

authApiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    if (isUnreachable(error)) {
      notifyUnreachable()
      return Promise.reject(error)
    }

    if (error.response?.status !== 401 || error.config === undefined || hasLoggedOut) {
      return Promise.reject(error)
    }

    // Assigned synchronously so concurrent 401s can never both start a refresh
    if (refreshPromise === null) {
      refreshPromise = performRefresh()
    }

    const refreshed = await refreshPromise

    if (!refreshed) {
      return Promise.reject(error)
    }

    // The retry re-runs the request interceptor, which picks up the new token
    return authApiClient.request(error.config)
  }
)

export { authApiClient, noAuthApiClient }

export const resetAuthState = (): void => {
  hasLoggedOut = false
  refreshPromise = null
}
