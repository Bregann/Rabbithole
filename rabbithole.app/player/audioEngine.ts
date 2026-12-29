import { volumeLeveller } from '@/helpers/volume'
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
 * Set while setTracks edits the playlist. Each edit reports its status at once, when the index fits neither the old
 * track list nor the new one, so a track change read then would send the player to the wrong song (and round again).
 */
let applyingTracks = false
let volume = 1
/** The songs in the playlist by the URL each was added with, which the current one keeps when a newer URL comes along */
const keyByUrl = new Map<string, string>()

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

/** Sets the volume for the song that's playing, and for the ones after it to start with */
const applyVolume = (player: AudioPlaylist) => {
  const gainByKey = new Map(tracks.map((track) => [track.key, track.gainDb]))
  const gains = Object.fromEntries([...keyByUrl].map(([url, key]) => [url, gainByKey.get(key) ?? 0]))
  volumeLeveller.apply(player, gains, volume)
}

/** Remembers the URLs of the songs now in the playlist and forgets the rest */
const rememberUrls = () => {
  const keys = new Set(tracks.map(keyOf))
  keyByUrl.forEach((key, url) => {
    if (!keys.has(key)) {
      keyByUrl.delete(url)
    }
  })
  tracks.forEach((track) => keyByUrl.set(track.url, track.key))
}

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
  if (applyingTracks) {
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
  if (applyingTracks) {
    return
  }

  // Android delivers its statuses late, and ExoPlayer counts emptying the playlist (see rebuild) as having finished.
  // By the time that arrives the new songs are in, and it would skip the first of them
  if (status.trackCount === 0 && tracks.length > 0) {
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
  created.addListener('trackChanged', () => {
    applyVolume(created)
    reportCurrentTrack(created)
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
    applyingTracks = true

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
      applyingTracks = false
    }

    rememberUrls()
    applyVolume(player)

    // The app chose this track, so it doesn't need reporting back
    reportedKey = next[currentIndex]?.key ?? null
    showOnLockScreen(player)
  },
  setLoop: (loop: AudioEngineLoop) => {
    getPlaylist().loop = LOOP_MODES[loop]
  },
  play: () => {
    const player = getPlaylist()
    // Again, as a browser won't turn a song up until something on the page has been pressed
    applyVolume(player)
    player.play()
  },
  pause: () => {
    getPlaylist().pause()
  },
  seek: (seconds) => {
    void getPlaylist().seekTo(seconds)
  },
  setVolume: (newVolume) => {
    volume = Math.min(1, Math.max(0, newVolume))
    applyVolume(getPlaylist())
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
