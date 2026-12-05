/** Token storage: expo-secure-store on Android/desktop, a no-op on the web (HttpOnly cookies) */
export interface KeychainHelper {
  getAccessToken: () => Promise<string | null>
  getRefreshToken: () => Promise<string | null>
  setTokens: (_accessToken: string, _refreshToken: string) => Promise<void>
  deleteTokens: () => Promise<void>
  /** The last access token read or written, for media requests that can't wait on secure storage */
  getCachedAccessToken: () => string | null
  subscribe: (_listener: () => void) => () => void
}
