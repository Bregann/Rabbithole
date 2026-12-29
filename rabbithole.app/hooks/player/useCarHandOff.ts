import { carLink } from '@/helpers/car'
import { AudioEngine } from '@/interfaces/AudioEngine'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { VolumeMode } from '@/interfaces/player/VolumeMode'
import { PlayerState } from '@/player/playerState'
import { savedQueueSlice } from '@/player/savedQueue'
import { targetLoudness } from '@/player/songGain'
import { RefObject, useEffect } from 'react'
import { AppState } from 'react-native'

interface UseCarHandOffOptions {
  username: string | null
  isPlaying: boolean
  quality: StreamQuality
  volumeMode: VolumeMode
  stateRef: RefObject<PlayerState>
  /** Where the current song has got to, in seconds */
  getPosition: () => number
  engineRef: RefObject<AudioEngine>
  /** Loads the queue the car saved, unless something else has been started here since the given queueId */
  loadCarQueue: (_queueId: number) => Promise<void>
}

/**
 * Keeps the car (Android Auto) in step with the app: links it once signed in, hands it the queue when it
 * connects (the car carries on from the same song and second) and takes the queue back when the app is opened
 * again after the car has played. The car only takes the queue while the app's is the newer one (see
 * CarBridge.handOff), so the phone playing anything takes it back too. Does nothing on the web.
 */
export function useCarHandOff({ username, isPlaying, quality, volumeMode, stateRef, getPosition, engineRef, loadCarQueue }: UseCarHandOffOptions) {
  useEffect(() => {
    if (username !== null) {
      carLink.link(quality)
    }
  }, [username, quality])

  useEffect(() => {
    if (username !== null) {
      void carLink.setTargetLoudness(targetLoudness(volumeMode))
    }
  }, [username, volumeMode])

  useEffect(() => {
    if (username === null) {
      return
    }

    return carLink.onCarConnected(() => {
      const { queue, index, isPlaying } = stateRef.current

      if (index < 0) {
        return
      }

      const slice = savedQueueSlice(queue, index)
      carLink.handOff(slice.songs, slice.index, Math.round(getPosition() * 1000), isPlaying).then((handedOff) => {
        if (handedOff && isPlaying) {
          engineRef.current.pause()
        }
      })
    })
  }, [username, stateRef, getPosition, engineRef])

  // Playing on the phone makes its queue the newest, so the car gets it next time it connects
  useEffect(() => {
    if (username !== null && isPlaying) {
      void carLink.takeBack()
    }
  }, [username, isPlaying])

  useEffect(() => {
    if (username === null) {
      return
    }

    const subscription = AppState.addEventListener('change', async (appState) => {
      const { queueId } = stateRef.current

      // A queue already playing on the phone is the one the user wants, whatever the car did
      if (appState === 'active' && (await carLink.takeBack()) && !stateRef.current.isPlaying) {
        await loadCarQueue(queueId)
      }
    })

    return () => subscription.remove()
  }, [username, stateRef, loadCarQueue])
}
