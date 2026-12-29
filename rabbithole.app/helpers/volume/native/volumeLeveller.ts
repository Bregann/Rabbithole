import { VolumeLeveller } from '@/interfaces/player/VolumeLeveller'
import { volumeLevels } from '@/modules/volume-levels'

export const volumeLeveller: VolumeLeveller = {
  apply: (playlist, gains, volume) => {
    if (volumeLevels === null) {
      playlist.volume = volume
      return
    }

    volumeLevels.apply(playlist, gains, volume).catch(() => {
      playlist.volume = volume
    })
  },
}
