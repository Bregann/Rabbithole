import { authApiClient } from '@/helpers/api/apiClient'
import { carLink } from '@/helpers/car'
import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlayerAction } from '@/player/playerReducer'
import { PlayerState } from '@/player/playerState'
import { queueKeeper } from '@/player/queueKeeper'
import { isServerNewer } from '@/player/savedQueue'
import { Dispatch, RefObject, useCallback, useEffect, useRef } from 'react'
import { AppState } from 'react-native'

interface UseSavedQueueOptions {
  username: string | null
  state: PlayerState
  stateRef: RefObject<PlayerState>
  /** Where the current song has got to, in seconds */
  getPosition: () => number
  dispatch: Dispatch<PlayerAction>
}

const fetchSavedQueue = async (): Promise<GetPlayQueueDto | null> => {
  try {
    const response = await authApiClient.get<GetPlayQueueDto>('/api/Player/GetPlayQueue')
    return response.status === 200 ? response.data : null
  } catch {
    return null
  }
}

/**
 * Saves the queue as it changes and brings it back when the app starts: this device's own copy straight away (it works
 * offline, and has the podcasts and audiobooks Navidrome can't hold), then the server's if the car or another device
 * has played since. Never over something the user has started in the meantime.
 */
export function useSavedQueue({ username, state, stateRef, getPosition, dispatch }: UseSavedQueueOptions) {
  // The queue as it was brought back. Until it's played or changed it isn't saved again: opening the app isn't
  // listening, and it would make an old queue look like the latest one
  const restored = useRef<{ songs: SongItem[], index: number } | null>(null)
  const hadQueue = useRef(false)

  const restoreFromServer = useCallback((queue: GetPlayQueueDto) => {
    queueKeeper.forget()
    restored.current = { songs: queue.songs, index: Math.max(0, queue.songs.findIndex((song) => song.id === queue.currentSongId)) }
    dispatch({ type: 'restore', songs: queue.songs, currentSongId: queue.currentSongId, positionSeconds: queue.positionMs / 1000 })
  }, [dispatch])

  /** After the car has played: loads the queue it saved, unless something has been started here since queueId */
  const loadCarQueue = useCallback(async (queueId: number) => {
    const local = username === null ? null : await queueKeeper.load(username)
    const queue = await fetchSavedQueue()

    if (queue !== null && isServerNewer(queue, local) && stateRef.current.queueId === queueId && !stateRef.current.isPlaying) {
      restoreFromServer(queue)
    }
  }, [username, stateRef, restoreFromServer])

  const { queue, index, isPlaying, source } = state
  useEffect(() => {
    if (username === null) {
      return
    }

    if (index < 0) {
      // Emptied by the user (a station stopped, the last song removed): it mustn't come back on the next start
      if (hadQueue.current) {
        hadQueue.current = false
        restored.current = null
        queueKeeper.changed(username, { songs: [], index: -1, positionSeconds: 0, source: null }, true)
      }

      return
    }

    hadQueue.current = true

    if (!isPlaying && restored.current !== null && restored.current.songs === queue && restored.current.index === index) {
      return
    }

    restored.current = null
    // Paused, or off the screen where a timer wouldn't come: saved now, as there may not be another chance
    const urgent = !isPlaying || AppState.currentState !== 'active'
    queueKeeper.changed(username, { songs: queue, index, positionSeconds: getPosition(), source }, urgent)
  }, [queue, index, isPlaying, source, username, getPosition])

  useEffect(() => {
    const subscription = AppState.addEventListener('change', (appState) => {
      if (appState !== 'active') {
        queueKeeper.progressed(getPosition())
        queueKeeper.flush()
      }
    })

    return () => subscription.remove()
  }, [getPosition])

  // Bring the queue back on sign in; stop everything on sign out
  const signedInAs = useRef<string | null>(null)
  useEffect(() => {
    if (username === null) {
      if (signedInAs.current !== null) {
        signedInAs.current = null
        hadQueue.current = false
        restored.current = null
        void queueKeeper.clear()
        dispatch({ type: 'reset' })
      }

      return
    }

    signedInAs.current = username
    let cancelled = false

    const restore = async () => {
      // The car first, if it played while the app was closed: it saves where it got to and stops, so the queue
      // loaded here is the car's, and the car doesn't keep a claim on it after the phone has moved on
      const carDone = carLink.takeBack()
      const local = await queueKeeper.load(username)

      if (!cancelled && local !== null && local.songs.length > 0 && stateRef.current.index < 0) {
        restored.current = { songs: local.songs, index: local.index }
        dispatch({
          type: 'restore', songs: local.songs, currentSongId: null, positionSeconds: local.positionSeconds, index: local.index, source: local.source,
        })
      }

      await carDone
      const server = await fetchSavedQueue()
      const { index: indexNow, queue: queueNow } = stateRef.current
      const untouched = indexNow < 0 || (restored.current !== null && restored.current.songs === queueNow && restored.current.index === indexNow)

      if (cancelled || server === null || !untouched) {
        return
      }

      if (isServerNewer(server, local)) {
        restoreFromServer(server)
      } else if (local !== null && !local.isOnServer) {
        // Changed here with no connection, or just before the app was closed: the car and other devices get it now
        queueKeeper.changed(username, local, true)
      }
    }

    restore().catch(() => {})

    return () => {
      cancelled = true
    }
  }, [username, stateRef, dispatch, restoreFromServer])

  /** Saves the queue on the server and waits for it, e.g. before another device carries on from it */
  const saveNow = useCallback(async () => {
    const { queue: songs, index: at, source: from } = stateRef.current

    if (username !== null && at >= 0) {
      await queueKeeper.saveNow(username, { songs, index: at, positionSeconds: getPosition(), source: from })
    }
  }, [username, stateRef, getPosition])

  return { saveNow, loadCarQueue }
}
