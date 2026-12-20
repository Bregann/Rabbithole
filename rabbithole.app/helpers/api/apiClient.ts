import { apiBaseUrl } from '@/helpers/api'
import { connectionStatus } from '@/helpers/api/connectionStatus'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { sessionEvents } from '@/helpers/auth/sessionEvents'
import { sessionTransport } from '@/helpers/auth'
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
/** Whether this outage has been mentioned: once is enough while downloads keep playing, until a request gets through again */
let unreachableNoticeShown = false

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
  } catch (error) {
    // No connection isn't a rejected session: stay signed in (and keep playing downloads) until it's back
    if (!isUnreachableError(error)) {
      await forceLogout()
    }

    return false
  } finally {
    refreshPromise = null
  }
}

/** One notice per outage, however many requests fail */
const notifyUnreachable = () => {
  connectionStatus.setOffline(true)

  if (!unreachableNoticeShown) {
    unreachableNoticeShown = true
    notificationHelper.error("Can't reach Rabbithole. Check your connection and try again")
  }
}

const reachable = <T>(response: T): T => {
  unreachableNoticeShown = false
  connectionStatus.setOffline(false)
  return response
}

const isUnreachable = (error: AxiosError) =>
  error.code === 'ECONNABORTED' || error.code === 'ERR_NETWORK' || UNREACHABLE_STATUSES.includes(error.response?.status ?? 0)

/** The request didn't get an answer from the API: no connection, a timeout, or the proxy says the API is down */
export const isUnreachableError = (error: unknown): boolean => axios.isAxiosError(error) && isUnreachable(error)

noAuthApiClient.interceptors.response.use(
  reachable,
  (error: AxiosError) => {
    if (isUnreachable(error)) {
      notifyUnreachable()
    }

    return Promise.reject(error)
  }
)

authApiClient.interceptors.request.use((config) => sessionTransport.addAuth(config))

authApiClient.interceptors.response.use(
  reachable,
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
