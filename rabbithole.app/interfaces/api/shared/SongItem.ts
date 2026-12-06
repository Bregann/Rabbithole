export interface SongItem {
  id: string
  title: string
  artistName: string
  artistId: string | null
  albumName: string
  albumId: string | null
  coverArtId: string | null
  /** The original file's MIME type, e.g. audio/flac */
  contentType: string | null
  durationSeconds: number
  trackNumber: number | null
  isFavourite: boolean
  playCount: number
}
