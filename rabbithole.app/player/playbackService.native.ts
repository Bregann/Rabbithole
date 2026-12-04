import { remoteCommands } from '@/player/remoteCommands'
import TrackPlayer, { Event } from 'react-native-track-player'

/** Runs in react-native-track-player's service: lock screen, notification and headset controls */
export async function playbackService() {
  TrackPlayer.addEventListener(Event.RemotePlay, () => TrackPlayer.play())
  TrackPlayer.addEventListener(Event.RemotePause, () => TrackPlayer.pause())
  TrackPlayer.addEventListener(Event.RemoteSeek, ({ position }) => TrackPlayer.seekTo(position))
  TrackPlayer.addEventListener(Event.RemoteNext, () => remoteCommands.emitNext())
  TrackPlayer.addEventListener(Event.RemotePrevious, () => remoteCommands.emitPrevious())
}
