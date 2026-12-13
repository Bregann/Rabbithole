import { QueryCacheStorage } from '@/interfaces/QueryCacheStorage'
import * as FileSystem from 'expo-file-system/legacy'

// A file rather than the secure store, which is meant for small values. The cache folder suits it: Android may clear
// it, and the app then loads everything afresh
const fileFor = (key: string) => `${FileSystem.cacheDirectory}${key}.json`

export const queryCacheStorage: QueryCacheStorage = {
  getItem: async (key) => {
    try {
      return await FileSystem.readAsStringAsync(fileFor(key))
    } catch {
      return null
    }
  },
  // A failed write throws, so the persister can drop the oldest data and try again
  setItem: (key, value) => FileSystem.writeAsStringAsync(fileFor(key), value),
  removeItem: async (key) => {
    await FileSystem.deleteAsync(fileFor(key), { idempotent: true }).catch(() => {})
  },
}
