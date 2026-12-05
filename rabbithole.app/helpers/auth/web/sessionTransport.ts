import { SessionTransport } from '@/interfaces/SessionTransport'
import { DeleteUserSessionRequest } from '@/interfaces/api/auth/DeleteUserSessionRequest'
import { LoginUserResponse } from '@/interfaces/api/auth/LoginUserResponse'
import { AxiosInstance, InternalAxiosRequestConfig } from 'axios'

export const sessionTransport: SessionTransport = {
  isMobile: false,
  // The browser sends the access token cookie itself
  addAuth: async (config: InternalAxiosRequestConfig) => config,
  refresh: async (client: AxiosInstance): Promise<boolean> => {
    const response = await client.post('/api/Auth/RefreshToken')
    return response.status === 200
  },
  saveLogin: async (_response: LoginUserResponse | null): Promise<void> => {},
  logoutRequest: async (): Promise<DeleteUserSessionRequest> => ({ refreshToken: null }),
  clear: async (): Promise<void> => {},
}
