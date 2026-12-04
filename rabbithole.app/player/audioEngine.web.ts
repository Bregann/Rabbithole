import { AudioEngine, AudioEngineEvents, AudioEngineTrack } from '@/interfaces/AudioEngine'

let audio: HTMLAudioElement | null = null
let events: AudioEngineEvents | null = null
let currentTrack: AudioEngineTrack | null = null

const bufferedEnd = (element: HTMLAudioElement): number => {
  const { buffered, currentTime } = element

  // The range that contains the playhead, so a seek ahead doesn't report the old range
  for (let i = 0; i < buffered.length; i++) {
    if (buffered.start(i) <= currentTime + 0.5 && buffered.end(i) >= currentTime) {
      return buffered.end(i)
    }
  }

  return buffered.length > 0 ? buffered.end(buffered.length - 1) : 0
}

const durationOf = (element: HTMLAudioElement): number =>
  Number.isFinite(element.duration) && element.duration > 0 ? element.duration : currentTrack?.durationSeconds ?? 0

const emitProgress = () => {
  if (audio === null) {
    return
  }

  const duration = durationOf(audio)
  events?.onProgress(audio.currentTime, duration, bufferedEnd(audio))

  if ('mediaSession' in navigator && duration > 0 && audio.currentTime <= duration) {
    try {
      navigator.mediaSession.setPositionState({ duration, position: audio.currentTime, playbackRate: audio.playbackRate })
    } catch {
      // Some browsers reject position state while the duration is still unknown
    }
  }
}

const setupMediaSession = () => {
  if (!('mediaSession' in navigator)) {
    return
  }

  navigator.mediaSession.setActionHandler('play', () => void audio?.play())
  navigator.mediaSession.setActionHandler('pause', () => audio?.pause())
  navigator.mediaSession.setActionHandler('nexttrack', () => events?.onRemoteNext())
  navigator.mediaSession.setActionHandler('previoustrack', () => events?.onRemotePrevious())
  navigator.mediaSession.setActionHandler('seekto', (details) => {
    if (audio !== null && details.seekTime !== undefined) {
      audio.currentTime = details.seekTime
      emitProgress()
    }
  })
}

const getAudio = (): HTMLAudioElement => {
  if (audio !== null) {
    return audio
  }

  const element = new Audio()
  element.preload = 'auto'
  element.crossOrigin = 'use-credentials'

  element.addEventListener('timeupdate', emitProgress)
  element.addEventListener('progress', emitProgress)
  element.addEventListener('durationchange', emitProgress)
  element.addEventListener('playing', () => events?.onStateChange(true, false))
  element.addEventListener('play', () => events?.onStateChange(true, element.readyState < 3))
  element.addEventListener('pause', () => events?.onStateChange(false, false))
  element.addEventListener('waiting', () => events?.onStateChange(!element.paused, true))
  element.addEventListener('ended', () => events?.onEnded())
  element.addEventListener('error', () => {
    // An emptied src (stop) also fires error; only report real failures
    if (element.getAttribute('src')) {
      events?.onError("Couldn't play this song")
    }
  })

  audio = element
  setupMediaSession()
  return element
}

const releaseBlobUrl = (element: HTMLAudioElement) => {
  const src = element.getAttribute('src')

  if (src?.startsWith('blob:')) {
    URL.revokeObjectURL(src)
  }
}

export const audioEngine: AudioEngine = {
  setEvents: (newEvents) => {
    events = newEvents
  },
  load: async (track, startSeconds, autoplay) => {
    const element = getAudio()
    currentTrack = track
    releaseBlobUrl(element)
    element.src = track.url

    if (startSeconds > 0) {
      element.addEventListener('loadedmetadata', () => {
        element.currentTime = startSeconds
      }, { once: true })
    }

    if ('mediaSession' in navigator) {
      navigator.mediaSession.metadata = new MediaMetadata({
        title: track.title,
        artist: track.artist,
        album: track.album,
        artwork: track.artworkUrl ? [{ src: track.artworkUrl, sizes: '600x600' }] : [],
      })
    }

    events?.onProgress(startSeconds, track.durationSeconds, 0)

    if (autoplay) {
      // Browsers can refuse to autoplay (e.g. right after a page load); the play button still works
      await element.play().catch(() => events?.onStateChange(false, false))
    } else {
      element.load()
    }
  },
  play: async () => {
    await getAudio().play().catch(() => events?.onStateChange(false, false))
  },
  pause: async () => {
    getAudio().pause()
  },
  seek: async (seconds) => {
    const element = getAudio()
    element.currentTime = seconds
    emitProgress()
  },
  setVolume: async (volume) => {
    getAudio().volume = Math.min(1, Math.max(0, volume))
  },
  stop: async () => {
    if (audio === null) {
      return
    }

    audio.pause()
    releaseBlobUrl(audio)
    audio.removeAttribute('src')
    audio.load()
    currentTrack = null

    if ('mediaSession' in navigator) {
      navigator.mediaSession.metadata = null
    }
  },
}
