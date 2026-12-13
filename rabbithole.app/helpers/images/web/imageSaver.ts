import { authApiClient } from '@/helpers/api/apiClient'
import { ImageSaver } from '@/interfaces/images/ImageSaver'

export const imageSaver: ImageSaver = {
  actionLabel: 'Download image',
  save: async (url, fileName) => {
    // Through axios rather than a plain link, so an expired session refreshes and the file keeps its name
    const response = await authApiClient.get<Blob>(url, { responseType: 'blob' })
    const objectUrl = URL.createObjectURL(response.data)

    const link = document.createElement('a')
    link.href = objectUrl
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()

    // The click has started the download by the next tick, so the blob can go
    setTimeout(() => URL.revokeObjectURL(objectUrl), 0)
  },
}
