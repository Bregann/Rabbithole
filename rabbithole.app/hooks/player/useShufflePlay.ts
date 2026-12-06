import { usePlayer } from '@/context/playerContext'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { getData } from '@/helpers/api/queryHelper'
import { ShuffleSource } from '@/interfaces/api/enums/ShuffleSource'
import { GetShuffleDto } from '@/interfaces/api/home/GetShuffleDto'
import { useState } from 'react'

/** "Shuffle library" / "Shuffle liked": asks the server for a random batch and plays it */
export function useShufflePlay() {
  const { play } = usePlayer()
  const [loadingSource, setLoadingSource] = useState<ShuffleSource | null>(null)

  const shuffle = async (source: ShuffleSource) => {
    setLoadingSource(source)

    try {
      const data = await getData<GetShuffleDto>('/api/Home/GetShuffle', { source })

      if (data.songs.length === 0) {
        notificationHelper.error(source === 'Liked' ? 'Heart some songs first' : 'Your library is empty')
        return
      }

      play(data.songs, 0, { kind: source === 'Liked' ? 'liked' : 'shuffle', id: null, name: source === 'Liked' ? 'Liked songs' : 'Your library' })
    } catch (error) {
      notificationHelper.error(error instanceof Error ? error.message : 'Something went wrong')
    } finally {
      setLoadingSource(null)
    }
  }

  return { shuffle, loadingSource }
}
