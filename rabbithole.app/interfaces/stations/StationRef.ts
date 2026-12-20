import { StationKind } from '@/interfaces/api/enums/StationKind'

/** A station to tune in to: the library, or a playlist, genre or decade (its first year) */
export interface StationRef {
  kind: StationKind
  id: string | null
}
