import { QueueStorage } from '@/interfaces/player/QueueStorage'
import * as FileSystem from 'expo-file-system/legacy'

// The documents folder, not the cache folder: Android clears the cache folder when space runs low
const directory = `${FileSystem.documentDirectory}queue/`
const pathFor = (name: string) => `${directory}${name}.json`

export const queueStorage: QueueStorage = {
  read: async (name) => {
    try {
      return await FileSystem.readAsStringAsync(pathFor(name))
    } catch {
      return null
    }
  },
  write: async (name, json) => {
    await FileSystem.makeDirectoryAsync(directory, { intermediates: true }).catch(() => {})
    // Written beside it and moved over, so the app being killed mid-write never leaves half a queue
    const temporaryPath = `${pathFor(name)}.part`
    await FileSystem.writeAsStringAsync(temporaryPath, json)
    await FileSystem.moveAsync({ from: temporaryPath, to: pathFor(name) })
  },
  remove: (name) => FileSystem.deleteAsync(pathFor(name), { idempotent: true }),
}
