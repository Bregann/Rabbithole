import { mediaHeaders } from '@/helpers/api/mediaUrls'
import { DownloadStorage } from '@/interfaces/downloads/DownloadStorage'
import * as FileSystem from 'expo-file-system/legacy'

// The documents folder, not the cache folder: Android clears the cache folder when space runs low
const directory = `${FileSystem.documentDirectory}downloads/`
const filesDirectory = `${directory}files/`
const indexPath = `${directory}index.json`

const pathFor = (name: string) => `${filesDirectory}${name}`

export const downloadStorage: DownloadStorage = {
  isSupported: () => FileSystem.documentDirectory !== null,
  readIndex: async () => {
    const info = await FileSystem.getInfoAsync(indexPath)
    return info.exists ? FileSystem.readAsStringAsync(indexPath) : null
  },
  writeIndex: async (json) => {
    await FileSystem.makeDirectoryAsync(directory, { intermediates: true }).catch(() => {})
    // Written beside it and moved over, so a crash mid-write never leaves half an index
    const temporaryPath = `${indexPath}.part`
    await FileSystem.writeAsStringAsync(temporaryPath, json)
    await FileSystem.moveAsync({ from: temporaryPath, to: indexPath })
  },
  saveFile: async (name, url, onProgress) => {
    await FileSystem.makeDirectoryAsync(filesDirectory, { intermediates: true }).catch(() => {})

    // Downloaded under a temporary name so a half-finished file is never played
    const path = pathFor(name)
    const temporaryPath = `${path}.part`
    const resumable = FileSystem.createDownloadResumable(url, temporaryPath, { headers: mediaHeaders() }, ({ totalBytesWritten, totalBytesExpectedToWrite }) => {
      onProgress(totalBytesExpectedToWrite > 0 ? totalBytesWritten / totalBytesExpectedToWrite : Number.NaN)
    })
    const result = await resumable.downloadAsync()

    if (result === undefined || result.status !== 200) {
      await FileSystem.deleteAsync(temporaryPath, { idempotent: true })
      return { status: result?.status ?? 0, bytes: 0 }
    }

    await FileSystem.moveAsync({ from: temporaryPath, to: path })
    const info = await FileSystem.getInfoAsync(path)
    return { status: 200, bytes: info.exists ? info.size : 0 }
  },
  fileUrl: async (name) => ((await FileSystem.getInfoAsync(pathFor(name))).exists ? pathFor(name) : null),
  deleteFile: (name) => FileSystem.deleteAsync(pathFor(name), { idempotent: true }),
  listFiles: () => FileSystem.readDirectoryAsync(filesDirectory).catch(() => []),
  deleteAll: () => FileSystem.deleteAsync(directory, { idempotent: true }),
  freeBytes: () => FileSystem.getFreeDiskStorageAsync().catch(() => null),
}
