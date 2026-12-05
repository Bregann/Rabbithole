import { AudioEngine, AudioEngineEvents, AudioEngineLoop, AudioEngineTrack } from '@/interfaces/AudioEngine'
import { planPlaylistEdits } from '@/player/playlistEdits'
import { AudioMetadata, AudioPlaylist, AudioPlaylistStatus, AudioSource, createAudioPlaylist, setAudioModeAsync } from 'expo-audio'

const STATUS_INTERVAL_MS = 500

// Lock screen, notification and media keys: play/pause, next and previous (which move through the playlist natively)
const LOCK_SCREEN_OPTIONS = { showNextTrack: true, showPreviousTrack: true, showSeekForward: false, showSeekBackward: false }

const LOOP_MODES = { none: 'none', one: 'single', all: 'all' } as const

/** Android reports a failed stream in the status; the web playlist just stops */
type StatusWithError = AudioPlaylistStatus & { error?: { message?: string } | null }

let playlist: AudioPlaylist | null = null
let events: AudioEngineEvents | null = null
let tracks: AudioEngineTrack[] = []
let lockScreenActive = false
let wasPlaying = false
let wasBuffering = false

const keyOf = (track: AudioEngineTrack) => track.key
// Any change to a waiting track's URL (newly cached) or headers (refreshed token) replaces it
const identityOf = (track: AudioEngineTrack) => `${track.key}|${track.url}|${JSON.stringify(track.headers ?? {})}`

const sourceOf = (track: AudioEngineTrack): AudioSource => ({ uri: track.url, headers: track.headers, name: track.title })

const metadataOf = (track: AudioEngineTrack): AudioMetadata => ({
  title: track.title,
  artist: track.artist,
  albumTitle: track.album,
  artworkUrl: track.artworkUrl ?? undefined,
})

const showOnLockScreen = (player: AudioPlaylist) => {
  const track = tracks[player.currentIndex]

  if (track === undefined) {
    return
  }

  if (lockScreenActive) {
    player.updateLockScreenMetadata(metadataOf(track))
  } else {
    player.setActiveForLockScreen(true, metadataOf(track), LOCK_SCREEN_OPTIONS)
    lockScreenActive = true
  }
}

const onStatus = (status: StatusWithError) => {
  events?.onProgress(status.currentTime, status.duration > 0 ? status.duration : tracks[status.currentIndex]?.durationSeconds ?? 0)

  if (status.playing !== wasPlaying || status.isBuffering !== wasBuffering) {
    wasPlaying = status.playing
    wasBuffering = status.isBuffering
    events?.onStateChange(status.playing, status.isBuffering)
  }

  if (status.error) {
    events?.onError("Couldn't play this song")
  }

  if (status.didJustFinish && status.currentIndex >= status.trackCount - 1) {
    events?.onEnded()
  }
}

const getPlaylist = (): AudioPlaylist => {
  if (playlist !== null) {
    return playlist
  }

  // Keep playing with the screen off or the app in the background, and pause other apps' audio
  setAudioModeAsync({ playsInSilentMode: true, shouldPlayInBackground: true, interruptionMode: 'doNotMix' }).catch(() => {})

  // The web sends its auth cookie with the audio requests; Android sends the headers on each track
  const created = createAudioPlaylist({ updateInterval: STATUS_INTERVAL_MS, loop: 'none', crossOrigin: 'use-credentials' })
  created.addListener('playlistStatusUpdate', onStatus)
  created.addListener('trackChanged', ({ currentIndex }) => {
    const track = tracks[currentIndex]

    if (track !== undefined) {
      showOnLockScreen(created)
      events?.onTrackChange(track.key)
    }
  })

  playlist = created
  return created
}

const rebuild = (player: AudioPlaylist, next: AudioEngineTrack[], currentIndex: number) => {
  player.clear()
  tracks = next
  next.forEach((track) => player.add(sourceOf(track)))

  if (currentIndex > 0) {
    player.skipTo(currentIndex)
  }
}

export const audioEngine: AudioEngine = {
  setEvents: (newEvents) => {
    events = newEvents
  },
  setTracks: (next, currentIndex) => {
    const player = getPlaylist()
    const plan = planPlaylistEdits({ current: tracks, currentIndex: player.currentIndex, next, nextIndex: currentIndex, keyOf, identityOf })

    if (plan.kind === 'rebuild') {
      rebuild(player, next, currentIndex)
    } else {
      for (const edit of plan.edits) {
        if (edit.type === 'skipTo') {
          player.skipTo(edit.index)
        } else if (edit.type === 'remove') {
          player.remove(edit.index)
        } else {
          player.insert(sourceOf(edit.track), edit.index)
        }
      }

      tracks = next
    }

    showOnLockScreen(player)
  },
  setLoop: (loop: AudioEngineLoop) => {
    getPlaylist().loop = LOOP_MODES[loop]
  },
  play: () => {
    getPlaylist().play()
  },
  pause: () => {
    getPlaylist().pause()
  },
  seek: (seconds) => {
    void getPlaylist().seekTo(seconds)
  },
  setVolume: (volume) => {
    getPlaylist().volume = Math.min(1, Math.max(0, volume))
  },
  stop: () => {
    if (playlist === null) {
      return
    }

    playlist.pause()
    playlist.clearLockScreenControls()
    playlist.clear()
    tracks = []
    lockScreenActive = false
  },
}
