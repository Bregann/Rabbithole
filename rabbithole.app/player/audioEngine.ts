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
/** The track last reported through onTrackChange (or set by the app), so each change is reported once */
let reportedKey: string | null = null
/**
 * True while setTracks edits the playlist. The web player reports each edit straight away, while `tracks` still
 * holds the old list, so a removal before the current track would be read as a move to another song, and the
 * player would follow it there
 */
let applyingEdits = false

const keyOf = (track: AudioEngineTrack) => track.key
// Any change to a waiting track's URL (newly cached, or a refreshed token) replaces it
const identityOf = (track: AudioEngineTrack) => `${track.key}|${track.url}`

const sourceOf = (track: AudioEngineTrack): AudioSource => ({ uri: track.url, name: track.title })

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

/**
 * Reports a track the player moved to by itself (end of a song, lock screen, media keys).
 * The index in Android's events is read when the event is sent, and the app may have removed tracks before the
 * current one by the time it arrives, so it would point one song too far. `currentIndex` is read from the player
 * synchronously, so it always matches `tracks`. Android also skips the event after such a removal, so status updates
 * check too.
 */
const reportCurrentTrack = (player: AudioPlaylist) => {
  if (applyingEdits) {
    return
  }

  const track = tracks[player.currentIndex]

  if (track === undefined || track.key === reportedKey) {
    return
  }

  reportedKey = track.key
  showOnLockScreen(player)
  events?.onTrackChange(track.key)
}

const onStatus = (status: StatusWithError) => {
  // Mid-edit statuses describe a half-built playlist; the next one after the edits says where things stand
  if (applyingEdits) {
    return
  }

  events?.onProgress(status.currentTime, status.duration > 0 ? status.duration : tracks[status.currentIndex]?.durationSeconds ?? 0)

  if (status.playing !== wasPlaying || status.isBuffering !== wasBuffering) {
    wasPlaying = status.playing
    wasBuffering = status.isBuffering
    events?.onStateChange(status.playing, status.isBuffering)
  }

  if (playlist !== null) {
    reportCurrentTrack(playlist)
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

  // The web sends its auth cookie with the audio requests; on Android the token is in each track's URL
  const created = createAudioPlaylist({ updateInterval: STATUS_INTERVAL_MS, loop: 'none', crossOrigin: 'use-credentials' })
  created.addListener('playlistStatusUpdate', onStatus)
  created.addListener('trackChanged', () => reportCurrentTrack(created))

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
    applyingEdits = true

    try {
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
    } finally {
      applyingEdits = false
    }

    // The app chose this track, so it doesn't need reporting back
    reportedKey = next[currentIndex]?.key ?? null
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
  setRate: (rate) => {
    getPlaylist().playbackRate = rate
  },
  stop: () => {
    if (playlist === null) {
      return
    }

    playlist.pause()
    playlist.clearLockScreenControls()
    playlist.clear()
    tracks = []
    reportedKey = null
    lockScreenActive = false
  },
}
