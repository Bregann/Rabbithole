import { ReleaseProtocol } from '@/interfaces/api/enums/ReleaseProtocol'
import { ReleaseSizeVerdict } from '@/interfaces/api/enums/ReleaseSizeVerdict'
import { SoulseekState } from '@/interfaces/api/enums/SoulseekState'

export interface GetReleasesDto {
  requestId: number
  artistName: string
  albumTitle: string
  coverUrl: string | null
  expectedTrackCount: number | null
  durationSeconds: number | null
  soulseek: SoulseekState
  /** Best first */
  releases: ReleaseItem[]
}

export interface ReleaseItem {
  guid: string
  indexerId: number
  indexer: string
  protocol: ReleaseProtocol
  title: string
  sizeBytes: number
  /** From the release's title, when it says */
  trackCount: number | null
  kbps: number | null
  quality: string
  seeders: number | null
  leechers: number | null
  rejections: string[]
  ageHours: number
  sizeVerdict: ReleaseSizeVerdict
  /** A Soulseek release while slskd is disconnected */
  isUnavailable: boolean
  isRecommended: boolean
}
