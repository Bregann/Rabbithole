import { localAudio } from '@/cache/localAudio'
import { useAuth } from '@/context/authContext'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { downloadManager } from '@/downloads/downloadManager'
import { authApiClient } from '@/helpers/api/apiClient'
import { keychainHelper } from '@/helpers/auth'
import { coverArtUrl, streamUrl, withMediaToken } from '@/helpers/api/mediaUrls'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { isOnDevice } from '@/helpers/ui/playerHelper'
import { isEpisode } from '@/helpers/ui/podcastHelper'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { AudioEngine, AudioEngineEvents, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { RecordPlaylistPlayRequest } from '@/interfaces/api/player/RecordPlaylistPlayRequest'
import { SavePlayQueueRequest } from '@/interfaces/api/player/SavePlayQueueRequest'
import { ScrobbleRequest } from '@/interfaces/api/player/ScrobbleRequest'
import { SaveEpisodeProgressRequest } from '@/interfaces/api/podcasts/SaveEpisodeProgressRequest'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { RepeatMode } from '@/interfaces/player/RepeatMode'
import { activeEngine } from '@/player/activeEngine'
import {
  EpisodeProgressTracker, advanceEpisodeTracker, emptyEpisodeTracker, hasUnsavedProgress, moveEpisodeTracker, startEpisodeTracker,
} from '@/player/episodeProgressTracker'
import { playerReducer } from '@/player/playerReducer'
import { initialPlayerState } from '@/player/playerState'
import { buildPlaylistWindow, PlaylistWindowEntry } from '@/player/playlistWindow'
import { advanceTracker, emptyTracker, startTracker } from '@/player/scrobbleTracker'
import { newShuffleSeed } from '@/player/shuffleHelper'
import { QueryClient, useQueryClient } from '@tanstack/react-query'
import { createContext, useCallback, useContext, useEffect, useMemo, useReducer, useRef, useState, useSyncExternalStore } from 'react'

const RESTART_THRESHOLD_SECONDS = 3
const MAX_SAVED_QUEUE = 1000

export interface PlayerProgress {
  position: number
  duration: number
}

interface PlayerActions {
  /** startSeconds starts the chosen song part way through, e.g. a podcast episode where the listener left it */
  play: (_songs: SongItem[], _startIndex: number, _source: PlaySource, _options?: { shuffle?: boolean, startSeconds?: number }) => void
  togglePlay: () => void
  seek: (_seconds: number) => void
  /** Jumps forwards or backwards from the current position, e.g. 30 seconds in a podcast */
  skipBy: (_seconds: number) => void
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

const EMPTY_PROGRESS: PlayerProgress = { position: 0, duration: 0 }

const PlayerContext = createContext<PlayerContextType | undefined>(undefined)
// Progress changes several times a second, so it has its own context and only the seek bars re-render
const PlayerProgressContext = createContext<PlayerProgress>(EMPTY_PROGRESS)

const postScrobble = (songId: string, submission: boolean) => {
  const request: ScrobbleRequest = { songId, submission }
  authApiClient.post('/api/Player/Scrobble', request).catch(() => {})
}

const toEngineTrack = (entry: PlaylistWindowEntry, cachedUrl: string | null, quality: StreamQuality): AudioEngineTrack => ({
  key: entry.key,
  songId: entry.song.id,
  coverArtId: entry.song.coverArtId,
  contentType: entry.song.contentType,
  quality,
  url: cachedUrl ?? withMediaToken(streamUrl(entry.song.id, quality)),
  title: entry.song.title,
  artist: entry.song.artistName,
  album: entry.song.albumName,
  artworkUrl: entry.song.coverArtId !== null
    ? downloadManager.coverUrl(entry.song.coverArtId) ?? withMediaToken(coverArtUrl(entry.song.coverArtId, 600))
    : null,
  durationSeconds: entry.song.durationSeconds,
})

/**
 * Saves the episode's place if it's moved since the last save. A queryClient refreshes the podcast pages once it's
 * saved: given when the listener stops or moves on, not for the saves made while it plays.
 */
const saveEpisodeProgress = (tracker: EpisodeProgressTracker, queryClient: QueryClient | null) => {
  if (!hasUnsavedProgress(tracker) || tracker.episodeId === null) {
    return
  }

  tracker.savedPosition = tracker.position
  const request: SaveEpisodeProgressRequest = { episodeId: tracker.episodeId, positionSeconds: Math.floor(tracker.position) }

  authApiClient.post('/api/Podcasts/SaveEpisodeProgress', request)
    .then(() => {
      queryClient?.invalidateQueries({ queryKey: [QueryKeys.Podcasts] })
      queryClient?.invalidateQueries({ queryKey: [QueryKeys.Podcast] })
    })
    .catch(() => {})
}

/** Given to an engine that's been switched away from, so a late event from it can't move the player */
const DETACHED_EVENTS: AudioEngineEvents = {
  onProgress: () => {},
  onStateChange: () => {},
  onTrackChange: () => {},
  onEnded: () => {},
  onError: () => {},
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
  const { quality, preloadCount, volume, spokenSpeed } = useDeviceSettings()
  const queryClient = useQueryClient()
  const [state, dispatch] = useReducer(playerReducer, initialPlayerState)
  const [progress, setProgress] = useState<PlayerProgress>(EMPTY_PROGRESS)
  const engine = useSyncExternalStore(activeEngine.subscribe, activeEngine.get, activeEngine.get)

  // Engine callbacks and actions read the latest values through refs, so they never go stale
  const stateRef = useRef(state)
  const qualityRef = useRef(quality)
  const progressRef = useRef(EMPTY_PROGRESS)
  const scrobbleRef = useRef(emptyTracker())
  const episodeRef = useRef(emptyEpisodeTracker())
  // The song the scrobble and episode trackers follow, so a song the engine moved on to by itself is noticed
  const trackedSongId = useRef<string | null>(null)
  const appliedLoadToken = useRef(0)

  useEffect(() => {
    stateRef.current = state
  }, [state])

  useEffect(() => {
    qualityRef.current = quality
  }, [quality])

  // Actions run outside render, so they reach the engine in use through a ref
  const engineRef = useRef<AudioEngine>(engine)

  const actions = useMemo<PlayerActions>(() => {
    const seek = (seconds: number) => {
      const target = Math.max(0, seconds)
      engineRef.current.seek(target)
      // A seek isn't listening time
      scrobbleRef.current.lastPosition = target
      moveEpisodeTracker(episodeRef.current, target)
      progressRef.current = { ...progressRef.current, position: target }
      setProgress(progressRef.current)
    }

    return {
      play: (songs, startIndex, source, options) => {
        dispatch({
          type: 'play', songs, startIndex, source, shuffle: options?.shuffle ?? false, seed: newShuffleSeed(), startSeconds: options?.startSeconds ?? 0,
        })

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

        if (isPlaying) {
          engineRef.current.pause()
        } else {
          engineRef.current.play()
        }
      },
      seek,
      skipBy: (seconds) => {
        const { position, duration } = progressRef.current
        seek(duration > 0 ? Math.min(position + seconds, duration - 1) : position + seconds)
      },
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

  // The slice of the queue the audio engine holds; it plays on through it natively
  const playlistWindow = useMemo(() => buildPlaylistWindow(state.queue, state.index, state.repeat), [state.queue, state.index, state.repeat])
  const windowRef = useRef(playlistWindow)

  // Rebuild the engine's tracks when one of them finishes downloading or the access token is refreshed
  const getCacheSignature = useCallback(
    () => playlistWindow.entries.map((entry) => (isOnDevice(localAudio.getStatus(entry.song.id, quality)) ? '1' : '0')).join(''),
    [playlistWindow, quality],
  )
  const cacheSignature = useSyncExternalStore(localAudio.subscribe, getCacheSignature, getCacheSignature)
  const accessToken = useSyncExternalStore(keychainHelper.subscribe, keychainHelper.getCachedAccessToken, keychainHelper.getCachedAccessToken)

  // Wire up the events of the engine in use. Switching engines (casting starting or stopping) stops the old one
  // and, unless the new one is adopted as it is, loads the current song there where it had got to (see EngineHandOver)
  useEffect(() => {
    const previous = engineRef.current
    engineRef.current = engine

    if (previous !== engine) {
      previous.setEvents(DETACHED_EVENTS)
      previous.stop()
      const handOver = activeEngine.handOver()

      if (handOver !== 'adopt') {
        dispatch({ type: 'reload', startSeconds: progressRef.current.position, autoplay: stateRef.current.isPlaying && handOver === 'resume' })
      }
    }

    const sendNowPlaying = () => {
      const tracker = scrobbleRef.current

      if (tracker.songId !== null && !tracker.nowPlayingSent) {
        tracker.nowPlayingSent = true
        postScrobble(tracker.songId, false)
      }
    }

    engine.setEvents({
      onProgress: (position, duration) => {
        progressRef.current = { position, duration }
        setProgress(progressRef.current)

        const outcome = advanceTracker(scrobbleRef.current, position)

        if (outcome === 'submit' && scrobbleRef.current.songId !== null) {
          postScrobble(scrobbleRef.current.songId, true)
          queryClient.invalidateQueries({ queryKey: [QueryKeys.Home] })
        } else if (outcome === 'restarted') {
          sendNowPlaying()
        }

        if (advanceEpisodeTracker(episodeRef.current, position)) {
          saveEpisodeProgress(episodeRef.current, null)
        }
      },
      onStateChange: (isPlaying, isBuffering) => {
        dispatch({ type: 'playbackState', isPlaying, isBuffering })

        if (!isPlaying && !isBuffering) {
          saveEpisodeProgress(episodeRef.current, queryClient)
        }

        if (isPlaying) {
          sendNowPlaying()
        }
      },
      onTrackChange: (key) => {
        const entry = windowRef.current.entries.find((candidate) => candidate.key === key)

        if (entry !== undefined) {
          dispatch({ type: 'trackChanged', index: entry.queueIndex })
        }
      },
      onEnded: () => dispatch({ type: 'next', auto: true }),
      onError: (message) => {
        notificationHelper.error(message)
        dispatch({ type: 'playbackState', isPlaying: false, isBuffering: false })
      },
    })
  }, [engine, queryClient])

  // Keep the engine's playlist in step with the queue, and start whatever the reducer asks to load
  const loadRequest = state.loadRequest
  useEffect(() => {
    let cancelled = false
    const { entries, currentIndex } = playlistWindow

    // Points the scrobble and episode trackers at the song now playing, saving the place in the episode it leaves
    const followSong = (song: SongItem, startSeconds: number) => {
      if (episodeRef.current.episodeId !== song.id) {
        saveEpisodeProgress(episodeRef.current, queryClient)
      }

      trackedSongId.current = song.id
      // Episodes aren't scrobbled: they aren't music, and Navidrome doesn't know them
      scrobbleRef.current = isEpisode(song) ? emptyTracker() : startTracker(song.id, song.durationSeconds, startSeconds)
      episodeRef.current = isEpisode(song) ? startEpisodeTracker(song.id, startSeconds) : emptyEpisodeTracker()
    }

    const sync = async () => {
      if (entries.length === 0) {
        appliedLoadToken.current = loadRequest.token
        saveEpisodeProgress(episodeRef.current, queryClient)
        trackedSongId.current = null
        scrobbleRef.current = emptyTracker()
        episodeRef.current = emptyEpisodeTracker()
        windowRef.current = playlistWindow
        engine.stop()
        progressRef.current = EMPTY_PROGRESS
        setProgress(EMPTY_PROGRESS)
        return
      }

      const cachedUrls = await Promise.all(entries.map((entry) => localAudio.getPlayableUrl(entry.song.id, quality)))

      if (cancelled) {
        return
      }

      windowRef.current = playlistWindow
      engine.setTracks(entries.map((entry, i) => toEngineTrack(entry, cachedUrls[i], quality)), currentIndex)

      const current = entries[currentIndex].song

      if (loadRequest.token !== appliedLoadToken.current) {
        appliedLoadToken.current = loadRequest.token
        followSong(current, loadRequest.startSeconds)
        engine.seek(loadRequest.startSeconds)
        progressRef.current = { position: loadRequest.startSeconds, duration: current.durationSeconds }
        setProgress(progressRef.current)

        if (loadRequest.autoplay) {
          engine.play()
        } else {
          engine.pause()
        }
      } else if (trackedSongId.current !== current.id) {
        // The engine moved on to the next song by itself
        followSong(current, 0)
      }
    }

    sync().catch(() => notificationHelper.error("Couldn't play this song"))

    return () => {
      cancelled = true
    }
  }, [engine, playlistWindow, quality, cacheSignature, accessToken, loadRequest, queryClient])

  // Repeat one and a queue short enough to sit whole in the playlist loop natively; anything else loops via the queue
  const repeat = state.repeat
  const coversQueue = playlistWindow.coversQueue
  useEffect(() => {
    engine.setLoop(repeat === 'one' ? 'one' : repeat === 'all' && coversQueue ? 'all' : 'none')
  }, [engine, repeat, coversQueue])

  // Spoken word plays at the speed chosen for it; music always at normal speed
  const { queue, index } = state
  const playingEpisode = index >= 0 && isEpisode(queue[index] ?? null)
  useEffect(() => {
    engine.setRate(playingEpisode ? spokenSpeed : 1)
  }, [engine, playingEpisode, spokenSpeed])

  // Download the next few songs ahead of time. Not episodes: they're long, and played once
  useEffect(() => {
    if (preloadCount === 0 || index < 0) {
      return
    }

    const upcoming = queue.slice(index + 1, index + 1 + preloadCount).filter((song) => !isEpisode(song))
    localAudio.prefetch(upcoming.map((song) => ({ songId: song.id, url: streamUrl(song.id, quality) })), quality)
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
    engine.setVolume(volume)
  }, [engine, volume])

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
