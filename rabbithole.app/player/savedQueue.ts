import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { SavePlayQueueRequest } from '@/interfaces/api/player/SavePlayQueueRequest'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { QueueSnapshot, SavedQueue } from '@/interfaces/player/SavedQueue'

/** The server keeps at most 1000 songs of a queue */
export const MAX_SAVED_QUEUE = 1000

/** The server's clock and this device's can differ a little */
const CLOCK_DIFFERENCE_MS = 10_000

/** The part of the queue to save or hand over: at most 1000 songs, with the current one among them */
export const savedQueueSlice = (queue: SongItem[], index: number): { songs: SongItem[], index: number } => {
  if (queue.length <= MAX_SAVED_QUEUE) {
    return { songs: queue, index }
  }

  const start = Math.min(Math.max(0, index - 100), queue.length - MAX_SAVED_QUEUE)
  return { songs: queue.slice(start, start + MAX_SAVED_QUEUE), index: index - start }
}

export const saveQueueRequest = ({ songs, index, positionSeconds }: QueueSnapshot): SavePlayQueueRequest => ({
  songIds: songs.map((song) => song.id),
  currentSongId: songs[index]?.id ?? null,
  positionMs: Math.round(positionSeconds * 1000),
})

/** Whether the server's queue was saved after this device last touched its own: by the car, or another device */
export const isServerNewer = (server: GetPlayQueueDto, local: SavedQueue | null) => {
  if (server.songs.length === 0) {
    return false
  }

  return local === null || (server.changedAt !== null && Date.parse(server.changedAt) > local.changedAt + CLOCK_DIFFERENCE_MS)
}
