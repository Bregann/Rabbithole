import { AudioEngine, AudioEngineEvents } from '@/interfaces/AudioEngine'
import { remoteCommands } from '@/player/remoteCommands'
import TrackPlayer, { AppKilledPlaybackBehavior, Capability, Event, State } from 'react-native-track-player'

let events: AudioEngineEvents | null = null
let setupPromise: Promise<void> | null = null

const setup = async () => {
  try {
    await TrackPlayer.setupPlayer({ autoHandleInterruptions: true })
  } catch {
    // Already set up (e.g. after a fast refresh)
  }

  await TrackPlayer.updateOptions({
    capabilities: [Capability.Play, Capability.Pause, Capability.SkipToNext, Capability.SkipToPrevious, Capability.SeekTo],
    compactCapabilities: [Capability.Play, Capability.Pause, Capability.SkipToNext],
    progressUpdateEventInterval: 0.5,
    android: { appKilledPlaybackBehavior: AppKilledPlaybackBehavior.StopPlaybackAndRemoveNotification },
  })

  TrackPlayer.addEventListener(Event.PlaybackProgressUpdated, ({ position, duration, buffered }) => {
    events?.onProgress(position, duration, buffered)
  })
  TrackPlayer.addEventListener(Event.PlaybackState, async ({ state }) => {
    const playWhenReady = await TrackPlayer.getPlayWhenReady()
    const isBuffering = state === State.Buffering || state === State.Loading
    events?.onStateChange(playWhenReady && state !== State.Ended && state !== State.Error, isBuffering)
  })
  TrackPlayer.addEventListener(Event.PlaybackQueueEnded, () => events?.onEnded())
  TrackPlayer.addEventListener(Event.PlaybackError, () => events?.onError("Couldn't play this song"))

  remoteCommands.onNext(() => events?.onRemoteNext())
  remoteCommands.onPrevious(() => events?.onRemotePrevious())
}

const ensureSetup = (): Promise<void> => {
  setupPromise ??= setup()
  return setupPromise
}

export const audioEngine: AudioEngine = {
  setEvents: (newEvents) => {
    events = newEvents
  },
  load: async (track, startSeconds, autoplay) => {
    await ensureSetup()
    await TrackPlayer.reset()
    await TrackPlayer.add({
      id: track.id,
      url: track.url,
      headers: track.headers,
      title: track.title,
      artist: track.artist,
      album: track.album,
      artwork: track.artworkUrl ?? undefined,
      duration: track.durationSeconds,
    })

    if (startSeconds > 0) {
      await TrackPlayer.seekTo(startSeconds)
    }

    events?.onProgress(startSeconds, track.durationSeconds, 0)

    if (autoplay) {
      await TrackPlayer.play()
    }
  },
  play: async () => {
    await ensureSetup()
    await TrackPlayer.play()
  },
  pause: async () => {
    await ensureSetup()
    await TrackPlayer.pause()
  },
  seek: async (seconds) => {
    await ensureSetup()
    await TrackPlayer.seekTo(seconds)
  },
  setVolume: async (volume) => {
    await ensureSetup()
    await TrackPlayer.setVolume(Math.min(1, Math.max(0, volume)))
  },
  stop: async () => {
    if (setupPromise !== null) {
      await TrackPlayer.reset()
    }
  },
}
