import { usePlayer } from '@/context/playerContext'
import { getData } from '@/helpers/api/queryHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { GetGenreShuffleDto } from '@/interfaces/api/library/GetGenreShuffleDto'
import { useState } from 'react'

/** A genre page's Shuffle: a random batch from the whole genre, not just the songs the page has loaded */
export function useGenreShuffle() {
  const { play } = usePlayer()
  const [loading, setLoading] = useState(false)

  const shuffle = async (genre: string) => {
    setLoading(true)

    try {
      const data = await getData<GetGenreShuffleDto>('/api/Library/GetGenreShuffle', { genre })
      play(data.songs, 0, { kind: 'genre', id: genre, name: genre })
    } catch (error) {
      notificationHelper.error(error instanceof Error ? error.message : 'Something went wrong')
    } finally {
      setLoading(false)
    }
  }

  return { shuffle, loading }
}
