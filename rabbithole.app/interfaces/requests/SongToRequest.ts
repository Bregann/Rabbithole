/** A song the library doesn't have. Lidarr only downloads whole albums, so requesting it means requesting its album */
export interface SongToRequest {
  artistName: string
  title: string
  albumName: string | null
}
