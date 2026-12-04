// The web app's tokens are HttpOnly cookies it never sees, so there's nothing to store
export const keychainHelper = {
  getAccessToken: async (): Promise<string | null> => null,
  getRefreshToken: async (): Promise<string | null> => null,
  setTokens: async (_accessToken: string, _refreshToken: string): Promise<void> => {},
  deleteTokens: async (): Promise<void> => {},
  getCachedAccessToken: (): string | null => null,
  subscribe: (_listener: () => void) => () => {},
}
