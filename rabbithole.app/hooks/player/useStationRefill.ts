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
  queueId: number
  queueLength: number
  index: number
  stateRef: RefObject<PlayerState>
  dispatch: Dispatch<PlayerAction>
  queryClient: QueryClient
}

/**
 * Keeps a station on air: when its queue runs low, asks the server for the next batch of songs and host clips and
 * adds it to the end. Once per queue at a time, and dropped if a new queue has started since it was asked for (something
 * else, or the same station tuned in again). A batch that fails is tried again on the next song.
 */
export function useStationRefill({ source, queueId, queueLength, index, stateRef, dispatch, queryClient }: UseStationRefillOptions) {
  const fetchingFor = useRef<number | null>(null)
  const runningLow = source?.kind === 'station' && index >= 0 && queueLength - 1 - index <= REFILL_WHEN_LEFT

  useEffect(() => {
    const station = stationOf(stateRef.current.source)

    if (!runningLow || station === null || fetchingFor.current === queueId) {
      return
    }

    fetchingFor.current = queueId
    fetchQueryData(queryClient, stationQuery({ kind: station.kind, id: station.id, opening: false, timeZone: deviceTimeZone() }))
      .then((batch) => {
        if (stateRef.current.queueId === queueId && batch.items.length > 0) {
          dispatch({ type: 'addToEnd', songs: batch.items })
        }
      })
      .catch(() => {})
      .finally(() => {
        if (fetchingFor.current === queueId) {
          fetchingFor.current = null
        }
      })
    // index: a batch that failed is tried again when the next song starts
  }, [runningLow, queueId, index, stateRef, dispatch, queryClient])
}
