/** Where the device keeps the queue between starts, as named pieces of JSON (player/queueKeeper) */
export interface QueueStorage {
  read: (_name: string) => Promise<string | null>
  write: (_name: string, _json: string) => Promise<void>
  remove: (_name: string) => Promise<void>
}
