import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { RepeatMode } from '@/interfaces/player/RepeatMode'

/** Asks the audio engine to (re)load the current song; a new token means "load now" */
export interface LoadRequest {
  token: number
  startSeconds: number
  autoplay: boolean
}

export interface PlayerState {
  queue: SongItem[]
  /** -1 when nothing is queued */
  index: number
  /** The queue's order before shuffle was turned on, so turning it off can restore it */
  unshuffled: SongItem[] | null
  shuffle: boolean
  repeat: RepeatMode
  source: PlaySource | null
  isPlaying: boolean
  isBuffering: boolean
  loadRequest: LoadRequest
}

export const initialPlayerState: PlayerState = {
  queue: [],
  index: -1,
  unshuffled: null,
  shuffle: false,
  repeat: 'off',
  source: null,
  isPlaying: false,
  isBuffering: false,
  loadRequest: { token: 0, startSeconds: 0, autoplay: false },
}
