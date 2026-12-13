/** How far a collection's download has got */
export interface CollectionDownloadStatus {
  /**
   * none: not downloaded. downloading: songs still to come. downloaded: every song is on the device.
   * incomplete: some songs failed (usually no connection) and will be tried again
   */
  state: 'none' | 'downloading' | 'downloaded' | 'incomplete'
  downloadedSongs: number
  totalSongs: number
  /** Space its songs take, counting songs it shares with other downloads */
  bytes: number
}
