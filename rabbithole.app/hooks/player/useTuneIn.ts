import { usePlayer } from '@/context/playerContext'
import { fetchQueryData, stationQuery } from '@/helpers/api/queryHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { stationSource } from '@/helpers/ui/stationHelper'
import { deviceTimeZone } from '@/helpers/ui/timeZoneHelper'
import { StationRef } from '@/interfaces/stations/StationRef'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'

/** Tunes in to a station: its opening batch (the host's ident, then songs and breaks) plays straight away */
export function useTuneIn() {
  const queryClient = useQueryClient()
  const { play } = usePlayer()
  const [tuning, setTuning] = useState<StationRef | null>(null)

  const tuneIn = async (station: StationRef) => {
    if (tuning !== null) {
      return
    }

    setTuning(station)

    try {
      const batch = await fetchQueryData(queryClient, stationQuery({ ...station, opening: true, timeZone: deviceTimeZone() }))
      play(batch.items, 0, stationSource(station, batch.name))
    } catch (error) {
      notificationHelper.error(error instanceof Error ? error.message : 'Something went wrong')
    } finally {
      setTuning(null)
    }
  }

  return { tuneIn, tuning }
}
