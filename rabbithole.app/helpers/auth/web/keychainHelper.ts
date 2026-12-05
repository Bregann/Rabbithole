import { KeychainHelper } from '@/interfaces/KeychainHelper'

// The web app's tokens are HttpOnly cookies it never sees, so there's nothing to store
export const keychainHelper: KeychainHelper = {
  getAccessToken: async () => null,
  getRefreshToken: async () => null,
  setTokens: async () => {},
  deleteTokens: async () => {},
  getCachedAccessToken: () => null,
  subscribe: () => () => {},
}
