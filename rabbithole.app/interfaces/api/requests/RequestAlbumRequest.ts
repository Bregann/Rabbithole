export interface RequestAlbumRequest {
  foreignAlbumId: string
  /** False to pick a release from the interactive search instead */
  searchAutomatically: boolean
}
