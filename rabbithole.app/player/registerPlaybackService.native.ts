import { playbackService } from '@/player/playbackService.native'
import TrackPlayer from 'react-native-track-player'

TrackPlayer.registerPlaybackService(() => playbackService)
