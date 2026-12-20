import { StationKind } from '@/interfaces/api/enums/StationKind'

export interface GetStationRequest {
  kind: StationKind
  /** The playlist id, the genre, or the decade's first year (1990). Not used for the library */
  id: string | null
  /** True when tuning in, so the host opens with the station's name; false when asking for more */
  opening: boolean
  /** The device's IANA time zone, so the host knows whether it's morning */
  timeZone: string | null
}
