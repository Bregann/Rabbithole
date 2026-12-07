import { usePlayer } from '@/context/playerContext'
import { fetchQueryData, radioQuery } from '@/helpers/api/queryHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { radioSource } from '@/helpers/ui/radioHelper'
import { RadioSeed } from '@/interfaces/radio/RadioSeed'
import { useQueryClient } from '@tanstack/react-query'

/** "Start radio" on a song, album or artist: asks the server for similar songs from the library and plays them */
export function useStartRadio() {
  const queryClient = useQueryClient()
  const { play } = usePlayer()

  return async (seed: RadioSeed) => {
    // Building one can take a moment (AudioMuse, then each song from Navidrome), so say it's on its way
    notificationHelper.success('Starting radio')

    try {
      const radio = await fetchQueryData(queryClient, radioQuery(seed))
      play(radio.songs, 0, radioSource(seed, radio.name))
    } catch (error) {
      notificationHelper.error(error instanceof Error ? error.message : 'Something went wrong')
    }
  }
}
