import { SongItem } from '@/interfaces/api/shared/SongItem'

/** The server keeps at most 1000 songs of a queue */
export const MAX_SAVED_QUEUE = 1000

/** The part of the queue to save or hand over: at most 1000 songs, with the current one among them */
export const savedQueueSlice = (queue: SongItem[], index: number): { songs: SongItem[], index: number } => {
  if (queue.length <= MAX_SAVED_QUEUE) {
    return { songs: queue, index }
  }

  const start = Math.min(Math.max(0, index - 100), queue.length - MAX_SAVED_QUEUE)
  return { songs: queue.slice(start, start + MAX_SAVED_QUEUE), index: index - start }
}
