import { SessionTransport } from '@/interfaces/SessionTransport'
import { keychainHelper } from '@/helpers/auth/native/keychainHelper'
import { DeleteUserSessionRequest } from '@/interfaces/api/auth/DeleteUserSessionRequest'
import { LoginUserResponse } from '@/interfaces/api/auth/LoginUserResponse'
import { RefreshTokenRequest } from '@/interfaces/api/auth/RefreshTokenRequest'
import { AxiosInstance, InternalAxiosRequestConfig } from 'axios'

export const sessionTransport: SessionTransport = {
  isMobile: true,
  addAuth: async (config: InternalAxiosRequestConfig) => {
    const accessToken = await keychainHelper.getAccessToken()

    if (accessToken !== null) {
      config.headers['Authorization'] = `Bearer ${accessToken}`
    }

    return config
  },
  refresh: async (client: AxiosInstance): Promise<boolean> => {
    const refreshToken = await keychainHelper.getRefreshToken()

    if (refreshToken === null) {
      return false
    }

    const request: RefreshTokenRequest = { refreshToken }
    const response = await client.post<LoginUserResponse>('/api/Auth/RefreshAppToken', request)

    // The no-auth client resolves 4xx, so check for real tokens before saving them
    if (response.status !== 200 || !response.data?.accessToken || !response.data?.refreshToken) {
      return false
    }

    await keychainHelper.setTokens(response.data.accessToken, response.data.refreshToken)
    return true
  },
  saveLogin: async (response: LoginUserResponse | null): Promise<void> => {
    if (response !== null) {
      await keychainHelper.setTokens(response.accessToken, response.refreshToken)
    }
  },
  logoutRequest: async (): Promise<DeleteUserSessionRequest> => ({ refreshToken: await keychainHelper.getRefreshToken() }),
  clear: () => keychainHelper.deleteTokens(),
}
