import { cacheManager } from '@/cache/cacheManager'
import { useAuth } from '@/context/authContext'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { authApiClient } from '@/helpers/apiClient'
import { coverArtUrl, mediaHeaders, streamUrl } from '@/helpers/mediaUrls'
import { notificationHelper } from '@/helpers/notificationHelper'
import { scrobbleThresholdSeconds } from '@/helpers/playerHelper'
import { QueryKeys } from '@/helpers/QueryKeys'
import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { RecordPlaylistPlayRequest } from '@/interfaces/api/player/RecordPlaylistPlayRequest'
import { SavePlayQueueRequest } from '@/interfaces/api/player/SavePlayQueueRequest'
import { ScrobbleRequest } from '@/interfaces/api/player/ScrobbleRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { RepeatMode } from '@/interfaces/player/RepeatMode'
import { audioEngine } from '@/player/audioEngine'
import { playerReducer } from '@/player/playerReducer'
import { initialPlayerState } from '@/player/playerState'
import { newShuffleSeed } from '@/player/shuffleHelper'
import { useQueryClient } from '@tanstack/react-query'
import { createContext, useContext, useEffect, useMemo, useReducer, useRef, useState } from 'react'

const RESTART_THRESHOLD_SECONDS = 3
const MAX_SAVED_QUEUE = 1000

export interface PlayerProgress {
  position: number
  duration: number
  buffered: number
}

interface PlayerActions {
  play: (_songs: SongItem[], _startIndex: number, _source: PlaySource, _options?: { shuffle?: boolean }) => void
  togglePlay: () => void
  seek: (_seconds: number) => void
  next: () => void
  previous: () => void
  playAt: (_index: number) => void
  toggleShuffle: () => void
  cycleRepeat: () => void
  addNext: (_songs: SongItem[]) => void
  addToEnd: (_songs: SongItem[]) => void
  removeAt: (_index: number) => void
  move: (_from: number, _to: number) => void
  clearUpcoming: () => void
  setSongFavourite: (_songId: string, _isFavourite: boolean) => void
}

interface PlayerContextType extends PlayerActions {
  queue: SongItem[]
  index: number
  currentSong: SongItem | null
  source: PlaySource | null
  shuffle: boolean
  repeat: RepeatMode
  isPlaying: boolean
  isBuffering: boolean
}

interface PlayerProviderProps {
  children: React.ReactNode
}

interface ScrobbleTracker {
  songId: string | null
  durationSeconds: number
  lastPosition: number
  listenedSeconds: number
  submitted: boolean
}

const EMPTY_PROGRESS: PlayerProgress = { position: 0, duration: 0, buffered: 0 }

const PlayerContext = createContext<PlayerContextType | undefined>(undefined)
// Progress changes several times a second, so it has its own context and only the seek bars re-render
const PlayerProgressContext = createContext<PlayerProgress>(EMPTY_PROGRESS)

const postScrobble = (songId: string, submission: boolean) => {
  const request: ScrobbleRequest = { songId, submission }
  authApiClient.post('/api/Player/Scrobble', request).catch(() => {})
}

/** The server keeps at most 1000 songs and needs the current one among them */
const queueToSave = (queue: SongItem[], index: number): SongItem[] => {
  if (queue.length <= MAX_SAVED_QUEUE) {
    return queue
  }

  const start = Math.min(Math.max(0, index - 100), queue.length - MAX_SAVED_QUEUE)
  return queue.slice(start, start + MAX_SAVED_QUEUE)
}

export function PlayerProvider({ children }: PlayerProviderProps) {
  const { user } = useAuth()
  const { quality, preloadCount, volume } = useDeviceSettings()
  const queryClient = useQueryClient()
  const [state, dispatch] = useReducer(playerReducer, initialPlayerState)
  const [progress, setProgress] = useState<PlayerProgress>(EMPTY_PROGRESS)

  // Engine callbacks and actions read the latest values through refs, so they never go stale
  const stateRef = useRef(state)
  const qualityRef = useRef(quality)
  const progressRef = useRef(EMPTY_PROGRESS)
  const scrobbleRef = useRef<ScrobbleTracker>({ songId: null, durationSeconds: 0, lastPosition: 0, listenedSeconds: 0, submitted: false })

  useEffect(() => {
    stateRef.current = state
  }, [state])

  useEffect(() => {
    qualityRef.current = quality
  }, [quality])

  const actions = useMemo<PlayerActions>(() => {
    const seek = (seconds: number) => {
      const target = Math.max(0, seconds)
      void audioEngine.seek(target)
      // A seek isn't listening time
      scrobbleRef.current.lastPosition = target
      progressRef.current = { ...progressRef.current, position: target }
      setProgress(progressRef.current)
    }

    return {
      play: (songs, startIndex, source, options) => {
        dispatch({ type: 'play', songs, startIndex, source, shuffle: options?.shuffle ?? false, seed: newShuffleSeed() })

        if (source.kind === 'playlist' && source.id !== null) {
          const request: RecordPlaylistPlayRequest = { playlistId: source.id }
          authApiClient.post('/api/Player/RecordPlaylistPlay', request)
            .then(() => queryClient.invalidateQueries({ queryKey: [QueryKeys.Home] }))
            .catch(() => {})
        }
      },
      togglePlay: () => {
        const { isPlaying, index } = stateRef.current

        if (index < 0) {
          return
        }

        void (isPlaying ? audioEngine.pause() : audioEngine.play())
      },
      seek,
      next: () => dispatch({ type: 'next', auto: false }),
      previous: () => {
        if (progressRef.current.position > RESTART_THRESHOLD_SECONDS) {
          seek(0)
        } else {
          dispatch({ type: 'previous' })
        }
      },
      playAt: (index) => dispatch({ type: 'playAt', index }),
      toggleShuffle: () => dispatch({ type: 'toggleShuffle', seed: newShuffleSeed() }),
      cycleRepeat: () => dispatch({ type: 'cycleRepeat' }),
      addNext: (songs) => dispatch({ type: 'addNext', songs }),
      addToEnd: (songs) => dispatch({ type: 'addToEnd', songs }),
      removeAt: (index) => dispatch({ type: 'removeAt', index }),
      move: (from, to) => dispatch({ type: 'move', from, to }),
      clearUpcoming: () => dispatch({ type: 'clearUpcoming' }),
      setSongFavourite: (songId, isFavourite) => dispatch({ type: 'updateSong', songId, changes: { isFavourite } }),
    }
  }, [queryClient])

  // Wire the audio engine's events up once
  useEffect(() => {
    const trackListening = (position: number) => {
      const tracker = scrobbleRef.current

      if (tracker.songId === null || tracker.submitted) {
        return
      }

      const delta = position - tracker.lastPosition
      tracker.lastPosition = position

      // Only count normal playback; jumps are seeks
      if (delta > 0 && delta < 2) {
        tracker.listenedSeconds += delta
      }

      if (tracker.listenedSeconds >= scrobbleThresholdSeconds(tracker.durationSeconds)) {
        tracker.submitted = true
        postScrobble(tracker.songId, true)
        queryClient.invalidateQueries({ queryKey: [QueryKeys.Home] })
      }
    }

    audioEngine.setEvents({
      onProgress: (position, duration, buffered) => {
        progressRef.current = { position, duration, buffered }
        setProgress(progressRef.current)
        trackListening(position)
      },
      onStateChange: (isPlaying, isBuffering) => dispatch({ type: 'playbackState', isPlaying, isBuffering }),
      onEnded: () => dispatch({ type: 'next', auto: true }),
      onError: (message) => {
        notificationHelper.error(message)
        dispatch({ type: 'playbackState', isPlaying: false, isBuffering: false })
      },
      onRemoteNext: actions.next,
      onRemotePrevious: actions.previous,
    })
  }, [actions, queryClient])

  // Load the current song whenever the reducer asks for it
  const loadToken = state.loadRequest.token
  useEffect(() => {
    if (loadToken === 0) {
      return
    }

    let cancelled = false
    const { queue, index, loadRequest } = stateRef.current
    const song = index >= 0 ? queue[index] ?? null : null
    const currentQuality = qualityRef.current

    const load = async () => {
      if (song === null) {
        scrobbleRef.current = { songId: null, durationSeconds: 0, lastPosition: 0, listenedSeconds: 0, submitted: false }
        await audioEngine.stop()

        if (!cancelled) {
          progressRef.current = EMPTY_PROGRESS
          setProgress(EMPTY_PROGRESS)
        }

        return
      }

      const cachedUrl = await cacheManager.getPlayableUrl(song.id, currentQuality)

      if (cancelled) {
        return
      }

      scrobbleRef.current = {
        songId: song.id,
        durationSeconds: song.durationSeconds,
        lastPosition: loadRequest.startSeconds,
        listenedSeconds: 0,
        submitted: false,
      }

      await audioEngine.load({
        id: song.id,
        url: cachedUrl ?? streamUrl(song.id, currentQuality),
        headers: cachedUrl === null ? mediaHeaders() : undefined,
        title: song.title,
        artist: song.artistName,
        album: song.albumName,
        artworkUrl: song.coverArtId !== null ? coverArtUrl(song.coverArtId, 600) : null,
        durationSeconds: song.durationSeconds,
      }, loadRequest.startSeconds, loadRequest.autoplay)

      if (loadRequest.autoplay) {
        postScrobble(song.id, false)
      }
    }

    load().catch(() => notificationHelper.error("Couldn't play this song"))

    return () => {
      cancelled = true
    }
  }, [loadToken])

  // Download the next few songs ahead of time
  const { queue, index } = state
  useEffect(() => {
    if (preloadCount === 0 || index < 0) {
      return
    }

    const upcoming = queue.slice(index + 1, index + 1 + preloadCount)
    cacheManager.prefetch(upcoming.map((song) => ({ songId: song.id, url: streamUrl(song.id, quality) })), quality)
  }, [queue, index, preloadCount, quality])

  // Save the queue to Navidrome so it follows the user to other devices
  const isPlaying = state.isPlaying
  const username = user?.username ?? null
  useEffect(() => {
    if (username === null || index < 0) {
      return
    }

    const timer = setTimeout(() => {
      const songs = queueToSave(queue, index)
      const request: SavePlayQueueRequest = {
        songIds: songs.map((song) => song.id),
        currentSongId: queue[index]?.id ?? null,
        positionMs: Math.round(progressRef.current.position * 1000),
      }

      authApiClient.post('/api/Player/SavePlayQueue', request).catch(() => {})
    }, 2000)

    return () => clearTimeout(timer)
  }, [queue, index, isPlaying, username])

  // Restore the saved queue on sign in; stop everything on sign out
  useEffect(() => {
    if (username === null) {
      if (stateRef.current.index >= 0) {
        dispatch({ type: 'reset' })
      }

      return
    }

    let cancelled = false

    authApiClient.get<GetPlayQueueDto>('/api/Player/GetPlayQueue')
      .then((response) => {
        if (!cancelled && response.status === 200 && stateRef.current.index < 0) {
          dispatch({
            type: 'restore',
            songs: response.data.songs,
            currentSongId: response.data.currentSongId,
            positionSeconds: response.data.positionMs / 1000,
          })
        }
      })
      .catch(() => {})

    return () => {
      cancelled = true
    }
  }, [username])

  useEffect(() => {
    void audioEngine.setVolume(volume)
  }, [volume])

  const value = useMemo<PlayerContextType>(() => ({
    ...actions,
    queue: state.queue,
    index: state.index,
    currentSong: state.index >= 0 ? state.queue[state.index] ?? null : null,
    source: state.source,
    shuffle: state.shuffle,
    repeat: state.repeat,
    isPlaying: state.isPlaying,
    isBuffering: state.isBuffering,
  }), [actions, state])

  return (
    <PlayerContext.Provider value={value}>
      <PlayerProgressContext.Provider value={progress}>{children}</PlayerProgressContext.Provider>
    </PlayerContext.Provider>
  )
}

export function usePlayer(): PlayerContextType {
  const context = useContext(PlayerContext)

  if (!context) {
    throw new Error('usePlayer must be used within PlayerProvider')
  }

  return context
}

export function usePlayerProgress(): PlayerProgress {
  return useContext(PlayerProgressContext)
}
