import { SongItem } from '@/interfaces/api/shared/SongItem'
import { PlaySource } from '@/interfaces/player/PlaySource'

/** What's playing, as it's saved: no songs means the user emptied the queue */
export interface QueueSnapshot {
  songs: SongItem[]
  index: number
  positionSeconds: number
  source: PlaySource | null
}

/** This device's own copy of the queue, read back when the app starts */
export interface SavedQueue extends QueueSnapshot {
  /** When it was last listened to or changed here, in milliseconds */
  changedAt: number
  /** Whether the server has it exactly as it is here */
  isOnServer: boolean
}
