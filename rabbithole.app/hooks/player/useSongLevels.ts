import { downloadManager } from '@/downloads/downloadManager'
import { downloadedSongs } from '@/downloads/downloadedCollections'
import { isScrobbled } from '@/helpers/ui/playerHelper'
import { VolumeMode } from '@/interfaces/player/VolumeMode'
import { PlayerState } from '@/player/playerState'
import { PlaylistWindowEntry } from '@/player/playlistWindow'
import { songGainDb } from '@/player/songGain'
import { songLevels } from '@/player/songLevels'
import { RefObject, useCallback, useEffect, useRef, useSyncExternalStore } from 'react'

/** A song playing past here has its volume left alone, or it would jump when its level arrives */
const SETTLED_SECONDS = 5

interface UseSongLevelsOptions {
  entries: PlaylistWindowEntry[]
  mode: VolumeMode
  username: string | null
  stateRef: RefObject<PlayerState>
  /** Where the current song has got to, in seconds */
  getPosition: () => number
}

/**
 * Volume levelling for the songs in the player: how far to turn each up or down (gainFor), and a signature that changes
 * when more is known about them. Music only: podcasts, audiobooks and a station's host play as they are.
 */
export function useSongLevels({ entries, mode, username, stateRef, getPosition }: UseSongLevelsOptions) {
  const isOn = mode !== 'Off' && username !== null

  useEffect(() => {
    if (isOn) {
      songLevels.want(entries.filter((entry) => isScrobbled(entry.song)).map((entry) => entry.song.id)).catch(() => {})
    }
  }, [isOn, entries])

  // Downloads are asked about once per start, while there's a connection to ask over
  useEffect(() => {
    if (!isOn) {
      return
    }

    downloadManager.setUser(username)
      .then(() => songLevels.fetchKnown([...new Set(downloadManager.getCollections().flatMap(downloadedSongs).filter(isScrobbled).map((song) => song.id))]))
      .catch(() => {})
  }, [isOn, username])

  const getSignature = useCallback(() => entries.map((entry) => songLevels.get(entry.song.id) ?? '').join('|'), [entries])
  const signature = useSyncExternalStore(songLevels.subscribe, getSignature, getSignature)

  const current = useRef<{ key: string, mode: VolumeMode, gainDb: number } | null>(null)
  const gainFor = useCallback((entry: PlaylistWindowEntry, isCurrent: boolean) => {
    const gainDb = isScrobbled(entry.song) ? songGainDb(songLevels.get(entry.song.id), mode) : 0

    if (!isCurrent) {
      return gainDb
    }

    const playing = current.current

    if (playing !== null && playing.key === entry.key && playing.mode === mode && stateRef.current.isPlaying && getPosition() > SETTLED_SECONDS) {
      return playing.gainDb
    }

    current.current = { key: entry.key, mode, gainDb }
    return gainDb
  }, [mode, stateRef, getPosition])

  return { signature, gainFor }
}
