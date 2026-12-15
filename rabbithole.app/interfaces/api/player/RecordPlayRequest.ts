import { RecentlyPlayedKind } from '@/interfaces/api/enums/RecentlyPlayedKind'

export interface RecordPlayRequest {
  kind: RecentlyPlayedKind
  /** The album, playlist, artist or song id; for a radio, its seed ("song:{id}", "album:{id}", "artist:{id}") */
  id: string
}
