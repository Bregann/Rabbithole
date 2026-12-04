// Resolved per platform by Metro: keychainHelper.native.ts (expo-secure-store) / keychainHelper.web.ts (no-op: the web uses cookies)
export declare const keychainHelper: {
  getAccessToken: () => Promise<string | null>
  getRefreshToken: () => Promise<string | null>
  setTokens: (_accessToken: string, _refreshToken: string) => Promise<void>
  deleteTokens: () => Promise<void>
  /** The last access token read or written, for media requests that can't wait on secure storage */
  getCachedAccessToken: () => string | null
  subscribe: (_listener: () => void) => () => void
}
