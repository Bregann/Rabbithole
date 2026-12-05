import { KeychainHelper } from '@/interfaces/KeychainHelper'
import * as SecureStore from 'expo-secure-store'

let cachedAccessToken: string | null = null
const listeners = new Set<() => void>()

const notify = () => listeners.forEach((listener) => listener())

const read = async (key: string): Promise<string | null> => {
  try {
    const value = await SecureStore.getItemAsync(key)
    return value && value.trim() !== '' ? value : null
  } catch (error) {
    console.log('error', error)
    return null
  }
}

const getAccessToken = async (): Promise<string | null> => {
  const token = await read('accessToken')

  if (token !== cachedAccessToken) {
    cachedAccessToken = token
    notify()
  }

  return token
}

const getRefreshToken = (): Promise<string | null> => read('refreshToken')

const setTokens = async (accessToken: string, refreshToken: string): Promise<void> => {
  try {
    await SecureStore.setItemAsync('accessToken', accessToken)
    await SecureStore.setItemAsync('refreshToken', refreshToken)
    cachedAccessToken = accessToken
    notify()
  } catch (error) {
    console.log('error', error)
  }
}

const deleteTokens = async (): Promise<void> => {
  try {
    await SecureStore.deleteItemAsync('accessToken')
    await SecureStore.deleteItemAsync('refreshToken')
    cachedAccessToken = null
    notify()
  } catch (error) {
    console.log('error', error)
  }
}

export const keychainHelper: KeychainHelper = {
  getAccessToken,
  getRefreshToken,
  setTokens,
  deleteTokens,
  getCachedAccessToken: () => cachedAccessToken,
  subscribe: (listener: () => void) => {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
}
