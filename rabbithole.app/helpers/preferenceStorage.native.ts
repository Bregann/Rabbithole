import { PreferenceStorage } from '@/interfaces/PreferenceStorage'
import * as SecureStore from 'expo-secure-store'

export const preferenceStorage: PreferenceStorage = {
  getItem: async (key) => {
    try {
      return await SecureStore.getItemAsync(key)
    } catch (error) {
      console.log('error', error)
      return null
    }
  },
  setItem: async (key, value) => {
    try {
      await SecureStore.setItemAsync(key, value)
    } catch (error) {
      console.log('error', error)
    }
  },
}
