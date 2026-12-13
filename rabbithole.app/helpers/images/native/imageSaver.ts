import { mediaHeaders } from '@/helpers/api/mediaUrls'
import { ImageSaver } from '@/interfaces/images/ImageSaver'
import * as FileSystem from 'expo-file-system/legacy'
import * as Sharing from 'expo-sharing'

export const imageSaver: ImageSaver = {
  actionLabel: 'Share image',
  save: async (url, fileName) => {
    // The cache folder: once it's been shared the app has no more use for it, and Android clears it when space runs low
    const path = `${FileSystem.cacheDirectory}${fileName}`
    const result = await FileSystem.downloadAsync(url, path, { headers: mediaHeaders() })

    if (result.status !== 200) {
      await FileSystem.deleteAsync(path, { idempotent: true })
      throw new Error(`The image couldn't be fetched (${result.status})`)
    }

    // Android won't let an app write to the gallery or Downloads without asking for storage access; the share sheet needs none
    await Sharing.shareAsync(path, { mimeType: 'image/png', dialogTitle: 'Share your wrap-up' })
  },
}
