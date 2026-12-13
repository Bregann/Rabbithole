import { usePlayer } from '@/context/playerContext'
import { mediaHeaders, previewUrl, withMediaToken } from '@/helpers/api/mediaUrls'
import { previewPlayer } from '@/player/previewPlayer'
import { useEffect, useState } from 'react'

/**
 * Deezer previews on a screen: one at a time, the main player paused while one plays, and stopped when the main
 * player starts again or the screen closes.
 */
export function usePreview() {
  const { isPlaying, togglePlay } = usePlayer()
  const [playingId, setPlayingId] = useState<number | null>(previewPlayer.current())

  useEffect(() => previewPlayer.subscribe(setPlayingId), [])

  useEffect(() => () => previewPlayer.stop(), [])

  useEffect(() => {
    if (isPlaying) {
      previewPlayer.stop()
    }
  }, [isPlaying])

  const toggle = (trackId: number) => {
    if (playingId === trackId) {
      previewPlayer.stop()
      return
    }

    if (isPlaying) {
      togglePlay()
    }

    previewPlayer.play(trackId, withMediaToken(previewUrl(trackId)), mediaHeaders())
  }

  return { playingId, toggle }
}
