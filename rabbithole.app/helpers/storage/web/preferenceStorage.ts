import { PreferenceStorage } from '@/interfaces/PreferenceStorage'

export const preferenceStorage: PreferenceStorage = {
  getItem: async (key) => {
    try {
      return window.localStorage.getItem(key)
    } catch {
      return null
    }
  },
  setItem: async (key, value) => {
    try {
      window.localStorage.setItem(key, value)
    } catch {
      // Private browsing can refuse storage; the preference just won't persist
    }
  },
}
