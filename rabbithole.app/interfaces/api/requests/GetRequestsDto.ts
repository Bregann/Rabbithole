import { RequestKind } from '@/interfaces/api/enums/RequestKind'
import { RequestStatus } from '@/interfaces/api/enums/RequestStatus'

export interface GetRequestsDto {
  /** False when the server has no Lidarr */
  enabled: boolean
  /** Null when there's no limit */
  weeklyLimit: number | null
  usedThisWeek: number
  /** When the oldest request in the last seven days drops out; null while some are left */
  nextFreeAt: string | null
  requests: RequestItem[]
}

export interface RequestItem {
  id: number
  kind: RequestKind
  artistName: string
  albumTitle: string | null
  coverUrl: string | null
  requestedAt: string
  status: RequestStatus
  /** 0 to 1 while downloading, when the download client reports it */
  progress: number | null
  statusMessage: string | null
}
