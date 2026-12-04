// Resolved per platform by Metro. The web signs in with HttpOnly cookies; Android and desktop builds keep
// tokens in secure storage and send them as a bearer token (Orbit's RefreshAppToken pattern).
import { DeleteUserSessionRequest } from '@/interfaces/api/auth/DeleteUserSessionRequest'
import { LoginUserResponse } from '@/interfaces/api/auth/LoginUserResponse'
import { AxiosInstance, InternalAxiosRequestConfig } from 'axios'

export declare const sessionTransport: {
  /** Sent as LoginUserRequest.isMobile */
  isMobile: boolean
  addAuth: (_config: InternalAxiosRequestConfig) => Promise<InternalAxiosRequestConfig>
  /** True when the session was refreshed and the request can be retried */
  refresh: (_client: AxiosInstance) => Promise<boolean>
  saveLogin: (_response: LoginUserResponse | null) => Promise<void>
  logoutRequest: () => Promise<DeleteUserSessionRequest>
  clear: () => Promise<void>
}
