import { authApiClient } from '@/helpers/api/apiClient'
import { apiBaseUrl } from '@/helpers/api'
import { CarLink } from '@/interfaces/CarLink'
import { LoginUserResponse } from '@/interfaces/api/auth/LoginUserResponse'
import { androidAuto } from '@/modules/android-auto'

export const carLink: CarLink = {
  link: async (quality) => {
    if (androidAuto === null) {
      return
    }

    try {
      if (await androidAuto.isLinked()) {
        await androidAuto.setQuality(quality)
        return
      }

      const response = await authApiClient.post<LoginUserResponse>('/api/Auth/CreateCarSession')

      if (response.status === 200) {
        await androidAuto.link(apiBaseUrl, response.data.accessToken, response.data.refreshToken, quality)
      }
    } catch {
      // Tried again next time the app starts
    }
  },
  setTargetLoudness: async (target) => {
    await androidAuto?.setTargetLoudness(target).catch(() => {})
  },
  unlink: async () => {
    await androidAuto?.unlink().catch(() => {})
  },
  onCarConnected: (listener) => {
    const subscription = androidAuto?.addListener('onCarConnected', listener)
    return () => subscription?.remove()
  },
  handOff: async (songs, index, positionMs, play) => {
    if (androidAuto === null) {
      return false
    }

    return androidAuto.handOff(songs, index, positionMs, play).catch(() => false)
  },
  takeBack: async () => {
    if (androidAuto === null) {
      return false
    }

    return androidAuto.takeBack().catch(() => false)
  },
}
