import { pluralise } from '@/helpers/ui/formatHelper'
import { ReleaseProtocol } from '@/interfaces/api/enums/ReleaseProtocol'
import { ReleaseSizeVerdict } from '@/interfaces/api/enums/ReleaseSizeVerdict'
import { RequestStatus } from '@/interfaces/api/enums/RequestStatus'
import { SoulseekState } from '@/interfaces/api/enums/SoulseekState'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { RequestItem } from '@/interfaces/api/requests/GetRequestsDto'

export type StatusTone = 'positive' | 'warning' | 'negative' | 'neutral'

const statusLabels: Record<RequestStatus, string> = {
  Requested: 'REQUESTED',
  Downloading: 'DOWNLOADING',
  Imported: 'IN YOUR LIBRARY',
  Failed: 'FAILED',
}

const statusTones: Record<RequestStatus, StatusTone> = {
  Requested: 'neutral',
  Downloading: 'warning',
  Imported: 'positive',
  Failed: 'negative',
}

export const requestStatusLabel = (request: RequestItem): string =>
  request.status === 'Downloading' && request.progress !== null
    ? `DOWNLOADING · ${Math.round(request.progress * 100)}%`
    : statusLabels[request.status]

export const requestStatusTone = (status: RequestStatus): StatusTone => statusTones[status]

export const requestTitle = (request: RequestItem): string => request.albumTitle ?? request.artistName

export const requestSubtitle = (request: RequestItem): string =>
  request.kind === 'Album' ? request.artistName : 'Artist · everything by them'

/** An album that isn't in yet can still have a release picked for it */
export const canChooseRelease = (request: RequestItem): boolean =>
  request.kind === 'Album' && request.status !== 'Imported'

const shortDay = (iso: string): string =>
  new Date(iso).toLocaleDateString('en-GB', { weekday: 'short', day: 'numeric', month: 'short' })

/** "2 of 5 requests used this week", or why there are none left */
export const allowanceLabel = (weeklyLimit: number | null, used: number, nextFreeAt: string | null): string => {
  if (weeklyLimit === null) {
    return `${pluralise(used, 'request')} this week · no limit`.toUpperCase()
  }

  if (used >= weeklyLimit && nextFreeAt !== null) {
    return `ALL ${weeklyLimit} REQUESTS USED · NEXT ONE ${shortDay(nextFreeAt).toUpperCase()}`
  }

  return `${used} OF ${weeklyLimit} REQUESTS USED THIS WEEK`
}

export const hasRequestsLeft = (weeklyLimit: number | null, used: number): boolean => weeklyLimit === null || used < weeklyLimit

const soulseekLabels: Record<SoulseekState, string> = {
  NotConfigured: 'Not set up',
  Connected: 'Connected',
  Connecting: 'Connecting…',
  Disconnected: 'Disconnected',
  Unreachable: "Can't reach slskd",
}

const soulseekTones: Record<SoulseekState, StatusTone> = {
  NotConfigured: 'neutral',
  Connected: 'positive',
  Connecting: 'warning',
  Disconnected: 'negative',
  Unreachable: 'negative',
}

export const soulseekStateLabel = (state: SoulseekState): string => soulseekLabels[state]

export const soulseekStateTone = (state: SoulseekState): StatusTone => soulseekTones[state]

/** Reconnecting helps only when slskd answered and isn't connected */
export const canReconnectSoulseek = (state: SoulseekState): boolean => state === 'Disconnected'

export const soulseekHint = (state: SoulseekState): string => {
  switch (state) {
    case 'Connected':
      return 'Soulseek downloads are available.'
    case 'Connecting':
      return 'slskd is signing in to Soulseek.'
    case 'Disconnected':
      return "slskd has lost Soulseek, so Soulseek results can't download until it reconnects."
    case 'Unreachable':
      return "Rabbithole can't reach slskd. Check it's running."
    default:
      return 'This server has no slskd.'
  }
}

const protocolLabels: Record<ReleaseProtocol, string> = {
  Soulseek: 'SOULSEEK',
  Torrent: 'TORRENT',
  Usenet: 'USENET',
  Other: 'OTHER',
}

export const protocolLabel = (protocol: ReleaseProtocol): string => protocolLabels[protocol]

export const formatBytes = (bytes: number): string => {
  if (bytes >= 1_000_000_000) {
    return `${(bytes / 1_000_000_000).toFixed(2)} GB`
  }

  return bytes >= 1_000_000 ? `${Math.round(bytes / 1_000_000)} MB` : `${Math.max(1, Math.round(bytes / 1000))} KB`
}

export const formatAge = (hours: number): string => {
  if (hours < 1) {
    return 'NOW'
  }

  if (hours < 48) {
    return `${Math.round(hours)}H`
  }

  const days = Math.round(hours / 24)
  return days < 60 ? `${days}D` : `${Math.round(days / 30)}MO`
}

const sizeVerdictLabels: Record<ReleaseSizeVerdict, string | null> = {
  Unknown: null,
  Expected: null,
  SuspiciouslySmall: 'Small for its format',
  SuspiciouslyLarge: 'Large for its format',
}

export const sizeVerdictLabel = (verdict: ReleaseSizeVerdict): string | null => sizeVerdictLabels[verdict]

/** "11 tracks", "10 of 11 tracks" or "? tracks" */
export const trackCountLabel = (release: ReleaseItem, expected: number | null): string => {
  if (release.trackCount === null) {
    return expected === null ? '? TRACKS' : `? OF ${expected} TRACKS`
  }

  return expected === null || release.trackCount === expected
    ? pluralise(release.trackCount, 'TRACK')
    : `${release.trackCount} OF ${expected} TRACKS`
}

export const trackCountMatches = (release: ReleaseItem, expected: number | null): boolean | null =>
  release.trackCount === null || expected === null ? null : release.trackCount === expected

/** Seeders for torrents; Soulseek and Usenet don't have them */
export const peersLabel = (release: ReleaseItem): string | null =>
  release.seeders === null ? null : `${release.seeders} SEED${release.seeders === 1 ? '' : 'S'}${release.leechers !== null ? ` · ${release.leechers} PEER${release.leechers === 1 ? '' : 'S'}` : ''}`

/** Why a release was picked as the recommended one, in a few words */
export const recommendationReasons = (release: ReleaseItem, expected: number | null): string[] => {
  const reasons: string[] = []

  if (trackCountMatches(release, expected) === true) {
    reasons.push('Every track')
  }

  if (release.sizeVerdict === 'Expected') {
    reasons.push('size fits the format')
  }

  reasons.push(release.quality)

  if (release.protocol === 'Soulseek') {
    reasons.push('from Soulseek')
  }

  return reasons
}

/** The search box on Requests is seeded from wherever it was opened: "Artist Album" for a missing song */
/** Why a song's request is its album: Lidarr only downloads whole albums */
export const songAlbumNote = (songTitle: string, albumTitle: string | null | undefined): string =>
  albumTitle !== null && albumTitle !== undefined
    ? `“${songTitle}” is on ${albumTitle}. Lidarr downloads whole albums, so you'll get all of it.`
    : `Lidarr downloads whole albums: request the one with “${songTitle}” on it.`

/** Soulseek results can't download while slskd is down, whatever it was when the search ran */
export const withSoulseekState = (releases: ReleaseItem[], state: SoulseekState | undefined): ReleaseItem[] => {
  const down = state === 'Disconnected' || state === 'Unreachable'
  return releases.map((release) => (down && release.protocol === 'Soulseek' && !release.isUnavailable ? { ...release, isUnavailable: true } : release))
}

/** The API's pick, unless it has become unavailable since */
export const recommendedRelease = (releases: ReleaseItem[]): ReleaseItem | null =>
  releases.find((release) => release.isRecommended && !release.isUnavailable) ?? null

export const releaseSearchMeta = (expectedTrackCount: number | null, durationSeconds: number | null, releaseCount: number): string =>
  [
    expectedTrackCount !== null ? pluralise(expectedTrackCount, 'TRACK') : null,
    durationSeconds !== null ? `${Math.round(durationSeconds / 60)} MIN` : null,
    pluralise(releaseCount, 'RELEASE'),
  ].filter((part) => part !== null).join(' · ')
