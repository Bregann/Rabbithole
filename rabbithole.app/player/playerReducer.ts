import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { PlayerState, initialPlayerState } from '@/player/playerState'
import { shuffleWithSeed } from '@/player/shuffleHelper'

export type PlayerAction =
  | { type: 'play', songs: SongItem[], startIndex: number, source: PlaySource, shuffle: boolean, seed: number, startSeconds: number }
  // index and source come with this device's own copy; the server only knows the current song's id
  | { type: 'restore', songs: SongItem[], currentSongId: string | null, positionSeconds: number, autoplay?: boolean, index?: number, source?: PlaySource | null }
  | { type: 'playAt', index: number }
  | { type: 'next', auto: boolean }
  | { type: 'trackChanged', index: number }
  | { type: 'previous' }
  | { type: 'toggleShuffle', seed: number }
  | { type: 'cycleRepeat' }
  | { type: 'addNext', songs: SongItem[] }
  | { type: 'addToEnd', songs: SongItem[] }
  | { type: 'removeAt', index: number }
  | { type: 'move', from: number, to: number }
  | { type: 'clearUpcoming' }
  | { type: 'reset' }
  | { type: 'reload', startSeconds: number, autoplay: boolean }
  | { type: 'playbackState', isPlaying: boolean, isBuffering: boolean }
  | { type: 'updateSong', songId: string, changes: Partial<SongItem> }

const load = (state: PlayerState, startSeconds: number, autoplay: boolean) => ({
  token: state.loadRequest.token + 1,
  startSeconds,
  autoplay,
})

/** Keeps the played part and the current song, shuffles what's still to come */
const shuffleUpcoming = (queue: SongItem[], index: number, seed: number) =>
  [...queue.slice(0, index + 1), ...shuffleWithSeed(queue.slice(index + 1), seed)]

/** Puts what's still to come back into its pre-shuffle order; songs added while shuffled go last */
const unshuffleUpcoming = (queue: SongItem[], index: number, unshuffled: SongItem[]) => {
  const order = new Map(unshuffled.map((song, position) => [song.id, position]))
  const upcoming = [...queue.slice(index + 1)]
    .sort((a, b) => (order.get(a.id) ?? Number.MAX_SAFE_INTEGER) - (order.get(b.id) ?? Number.MAX_SAFE_INTEGER))

  return [...queue.slice(0, index + 1), ...upcoming]
}

const insertAt = (songs: SongItem[], position: number, inserted: SongItem[]) =>
  [...songs.slice(0, position), ...inserted, ...songs.slice(position)]

export function playerReducer(state: PlayerState, action: PlayerAction): PlayerState {
  switch (action.type) {
    case 'play': {
      if (action.songs.length === 0) {
        return state
      }

      const startIndex = Math.min(Math.max(action.startIndex, 0), action.songs.length - 1)
      // A station is random already, and its host's clips have to stay between the right songs. The user's shuffle is held
      // while it plays, not lost
      const isStation = action.source.kind === 'station'
      const wantsShuffle = action.shuffle || state.shuffle || state.shuffleHeld
      const shuffle = !isStation && wantsShuffle

      // Shuffling starts from the chosen song and shuffles the rest
      const queue = shuffle
        ? [action.songs[startIndex], ...shuffleWithSeed(action.songs.filter((_, i) => i !== startIndex), action.seed)]
        : action.songs

      return {
        ...state,
        queue,
        index: shuffle ? 0 : startIndex,
        unshuffled: shuffle ? action.songs : null,
        shuffle,
        shuffleHeld: isStation && wantsShuffle,
        source: action.source,
        loadRequest: load(state, action.startSeconds, true),
        queueId: state.queueId + 1,
      }
    }

    case 'restore': {
      if (action.songs.length === 0) {
        return state
      }

      const index = action.index !== undefined
        ? Math.min(Math.max(action.index, 0), action.songs.length - 1)
        : Math.max(0, action.songs.findIndex((song) => song.id === action.currentSongId))

      return {
        ...state,
        queue: action.songs,
        index,
        unshuffled: null,
        shuffle: false,
        shuffleHeld: false,
        source: action.source ?? { kind: 'queue', id: null, name: 'Your queue' },
        loadRequest: load(state, action.positionSeconds, action.autoplay ?? false),
        queueId: state.queueId + 1,
      }
    }

    case 'playAt':
      if (action.index < 0 || action.index >= state.queue.length) {
        return state
      }

      return { ...state, index: action.index, loadRequest: load(state, 0, true) }

    case 'next': {
      if (state.index < 0) {
        return state
      }

      if (action.auto && state.repeat === 'one') {
        return { ...state, loadRequest: load(state, 0, true) }
      }

      if (state.index < state.queue.length - 1) {
        return { ...state, index: state.index + 1, loadRequest: load(state, 0, state.isPlaying || action.auto) }
      }

      if (state.repeat === 'all') {
        return { ...state, index: 0, loadRequest: load(state, 0, true) }
      }

      // End of the queue: stop on the first song, ready to start again
      return { ...state, index: 0, isPlaying: false, loadRequest: load(state, 0, false) }
    }

    // The audio engine already moved on by itself (end of a song, lock screen, media keys): follow it, no reload
    case 'trackChanged':
      if (action.index === state.index || action.index < 0 || action.index >= state.queue.length) {
        return state
      }

      return { ...state, index: action.index }

    case 'previous': {
      if (state.index < 0) {
        return state
      }

      if (state.index > 0) {
        return { ...state, index: state.index - 1, loadRequest: load(state, 0, state.isPlaying) }
      }

      const wrapTo = state.repeat === 'all' ? state.queue.length - 1 : 0
      return { ...state, index: wrapTo, loadRequest: load(state, 0, state.isPlaying) }
    }

    case 'toggleShuffle':
      if (state.source?.kind === 'station') {
        return state
      }

      if (state.shuffle) {
        return {
          ...state,
          shuffle: false,
          queue: state.unshuffled ? unshuffleUpcoming(state.queue, state.index, state.unshuffled) : state.queue,
          unshuffled: null,
        }
      }

      return {
        ...state,
        shuffle: true,
        unshuffled: state.queue,
        queue: shuffleUpcoming(state.queue, state.index, action.seed),
      }

    case 'cycleRepeat':
      return { ...state, repeat: state.repeat === 'off' ? 'all' : state.repeat === 'all' ? 'one' : 'off' }

    case 'addNext':
    case 'addToEnd': {
      if (action.songs.length === 0) {
        return state
      }

      // Nothing playing yet: start with what was added
      if (state.index < 0) {
        return {
          ...state,
          queue: action.songs,
          index: 0,
          source: { kind: 'queue', id: null, name: 'Your queue' },
          loadRequest: load(state, 0, true),
          queueId: state.queueId + 1,
        }
      }

      const position = action.type === 'addNext' ? state.index + 1 : state.queue.length

      return {
        ...state,
        queue: insertAt(state.queue, position, action.songs),
        unshuffled: state.unshuffled ? [...state.unshuffled, ...action.songs] : null,
      }
    }

    case 'removeAt': {
      if (action.index < 0 || action.index >= state.queue.length) {
        return state
      }

      const queue = state.queue.filter((_, i) => i !== action.index)

      if (queue.length === 0) {
        return { ...initialPlayerState, shuffle: state.shuffle, shuffleHeld: state.shuffleHeld, repeat: state.repeat, loadRequest: load(state, 0, false), queueId: state.queueId + 1 }
      }

      if (action.index < state.index) {
        return { ...state, queue, index: state.index - 1 }
      }

      if (action.index > state.index) {
        return { ...state, queue }
      }

      // Removing the current song moves on to the one after it
      return { ...state, queue, index: Math.min(state.index, queue.length - 1), loadRequest: load(state, 0, state.isPlaying) }
    }

    case 'move': {
      const { from, to } = action

      if (from === to || from < 0 || to < 0 || from >= state.queue.length || to >= state.queue.length) {
        return state
      }

      const queue = [...state.queue]
      const [moved] = queue.splice(from, 1)
      queue.splice(to, 0, moved)

      let index = state.index
      if (from === state.index) {
        index = to
      } else if (from < state.index && to >= state.index) {
        index -= 1
      } else if (from > state.index && to <= state.index) {
        index += 1
      }

      return { ...state, queue, index }
    }

    case 'clearUpcoming':
      return {
        ...state,
        queue: state.queue.slice(0, state.index + 1),
        unshuffled: state.unshuffled ? state.queue.slice(0, state.index + 1) : null,
      }

    case 'reset':
      return { ...initialPlayerState, loadRequest: load(state, 0, false), queueId: state.queueId + 1 }

    // Load the current song again at a position, e.g. on another engine when casting starts or stops
    case 'reload':
      if (state.index < 0) {
        return state
      }

      return { ...state, loadRequest: load(state, action.startSeconds, action.autoplay) }

    case 'playbackState':
      if (state.isPlaying === action.isPlaying && state.isBuffering === action.isBuffering) {
        return state
      }

      return { ...state, isPlaying: action.isPlaying, isBuffering: action.isBuffering }

    case 'updateSong': {
      const update = (songs: SongItem[]) =>
        songs.map((song) => (song.id === action.songId ? { ...song, ...action.changes } : song))

      return { ...state, queue: update(state.queue), unshuffled: state.unshuffled ? update(state.unshuffled) : null }
    }
  }
}
