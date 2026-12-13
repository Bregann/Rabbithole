import { QueryCacheStorage } from '@/interfaces/QueryCacheStorage'

export const queryCacheStorage: QueryCacheStorage = {
  getItem: async (key) => {
    try {
      return window.localStorage.getItem(key)
    } catch {
      return null
    }
  },
  // Throws when storage is full (browsers allow a few MB), so the persister can drop the oldest data and try again
  setItem: async (key, value) => {
    window.localStorage.setItem(key, value)
  },
  removeItem: async (key) => {
    try {
      window.localStorage.removeItem(key)
    } catch {
      // Nothing was stored
    }
  },
}
