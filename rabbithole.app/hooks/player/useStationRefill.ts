import { fetchQueryData, stationQuery } from '@/helpers/api/queryHelper'
import { stationOf } from '@/helpers/ui/stationHelper'
import { deviceTimeZone } from '@/helpers/ui/timeZoneHelper'
import { PlaySource } from '@/interfaces/player/PlaySource'
import { PlayerAction } from '@/player/playerReducer'
import { PlayerState } from '@/player/playerState'
import { QueryClient } from '@tanstack/react-query'
import { Dispatch, RefObject, useEffect, useRef } from 'react'

/** Fetch the next batch when this many songs (and host clips) are left after the one playing */
const REFILL_WHEN_LEFT = 3

interface UseStationRefillOptions {
  source: PlaySource | null
  queueLength: number
  index: number
  stateRef: RefObject<PlayerState>
  dispatch: Dispatch<PlayerAction>
  queryClient: QueryClient
}

/**
 * Keeps a station on air: when its queue runs low, asks the server for the next batch of songs and host clips and
 * adds it to the end. Once per station at a time, and dropped if something else has been played since it was asked for.
 * A batch that fails is tried again on the next song.
 */
export function useStationRefill({ source, queueLength, index, stateRef, dispatch, queryClient }: UseStationRefillOptions) {
  const fetchingFor = useRef<string | null>(null)
  const sourceId = source?.kind === 'station' ? source.id : null
  const runningLow = sourceId !== null && index >= 0 && queueLength - 1 - index <= REFILL_WHEN_LEFT

  useEffect(() => {
    const station = stationOf(stateRef.current.source)

    if (!runningLow || station === null || fetchingFor.current === sourceId) {
      return
    }

    fetchingFor.current = sourceId
    fetchQueryData(queryClient, stationQuery({ kind: station.kind, id: station.id, opening: false, timeZone: deviceTimeZone() }))
      .then((batch) => {
        const current = stateRef.current.source
        if (current?.kind === 'station' && current.id === sourceId && batch.items.length > 0) {
          dispatch({ type: 'addToEnd', songs: batch.items })
        }
      })
      .catch(() => {})
      .finally(() => {
        fetchingFor.current = null
      })
    // index: a batch that failed is tried again when the next song starts
  }, [runningLow, sourceId, index, stateRef, dispatch, queryClient])
}
