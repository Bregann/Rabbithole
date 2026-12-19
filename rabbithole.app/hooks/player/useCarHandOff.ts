import { authApiClient } from '@/helpers/api/apiClient'
import { carLink } from '@/helpers/car'
import { AudioEngine } from '@/interfaces/AudioEngine'
import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { PlayerAction } from '@/player/playerReducer'
import { PlayerState } from '@/player/playerState'
import { savedQueueSlice } from '@/player/savedQueue'
import { Dispatch, RefObject, useEffect } from 'react'
import { AppState } from 'react-native'

interface UseCarHandOffOptions {
  username: string | null
  isPlaying: boolean
  quality: StreamQuality
  stateRef: RefObject<PlayerState>
  /** Where the current song has got to, in seconds */
  getPosition: () => number
  engineRef: RefObject<AudioEngine>
  dispatch: Dispatch<PlayerAction>
}

/**
 * Keeps the car (Android Auto) in step with the app: links it once signed in, hands it the queue when it
 * connects (the car carries on from the same song and second) and takes the queue back when the app is opened
 * again after the car has played. The car only takes the queue while the app's is the newer one (see
 * CarBridge.handOff), so the phone playing anything takes it back too. Does nothing on the web.
 */
export function useCarHandOff({ username, isPlaying, quality, stateRef, getPosition, engineRef, dispatch }: UseCarHandOffOptions) {
  useEffect(() => {
    if (username !== null) {
      carLink.link(quality)
    }
  }, [username, quality])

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
      // A queue already playing on the phone is the one the user wants, whatever the car did
      if (appState !== 'active' || !(await carLink.takeBack()) || stateRef.current.isPlaying) {
        return
      }

      try {
        const response = await authApiClient.get<GetPlayQueueDto>('/api/Player/GetPlayQueue')

        if (response.status === 200) {
          dispatch({
            type: 'restore',
            songs: response.data.songs,
            currentSongId: response.data.currentSongId,
            positionSeconds: response.data.positionMs / 1000,
          })
        }
      } catch {
        // The app keeps the queue it had
      }
    })

    return () => subscription.remove()
  }, [username, stateRef, dispatch])
}
