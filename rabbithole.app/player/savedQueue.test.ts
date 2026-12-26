import { describe, expect, it } from 'vitest'
import { GetPlayQueueDto } from '@/interfaces/api/player/GetPlayQueueDto'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { SavedQueue } from '@/interfaces/player/SavedQueue'
import { isServerNewer } from '@/player/savedQueue'

const songs = [{ id: 'a' } as SongItem]
const at = Date.parse('2026-12-25T10:00:00Z')
const local: SavedQueue = { songs, index: 0, positionSeconds: 0, source: null, changedAt: at, isOnServer: true }
const server = (changedAt: string | null): GetPlayQueueDto => ({ songs, currentSongId: 'a', positionMs: 0, changedAt })

describe('isServerNewer', () => {
  it('uses the server when the car or another device has played since', () => {
    expect(isServerNewer(server('2026-12-25T10:05:00Z'), local)).toBe(true)
  })

  it("keeps this device's queue when the server's is the older one", () => {
    expect(isServerNewer(server('2026-12-25T09:55:00Z'), local)).toBe(false)
  })

  it("keeps this device's queue when the server has the same one, saved a moment later", () => {
    expect(isServerNewer(server('2026-12-25T10:00:02Z'), local)).toBe(false)
  })

  it("uses the server when this device has no copy, unless there's nothing there", () => {
    expect(isServerNewer(server(null), null)).toBe(true)
    expect(isServerNewer({ songs: [], currentSongId: null, positionMs: 0, changedAt: null }, null)).toBe(false)
  })
})
