import { preferenceStorage } from '@/helpers/storage'
import { PLAYBACK_SPEEDS } from '@/helpers/ui/podcastHelper'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { createContext, useContext, useEffect, useMemo, useState } from 'react'

const QUALITY_KEY = 'rabbithole_stream_quality'
const PRELOAD_KEY = 'rabbithole_preload_count'
const VOLUME_KEY = 'rabbithole_volume'
const SPOKEN_SPEED_KEY = 'rabbithole_spoken_speed'

export const preloadOptions = [0, 3, 5, 10]
const qualities: StreamQuality[] = ['Original', 'High', 'Medium', 'Low']

interface DeviceSettingsContextType {
  quality: StreamQuality
  /** How many upcoming songs to download ahead of time */
  preloadCount: number
  volume: number
  /** Playback speed for podcast episodes; songs always play at normal speed */
  spokenSpeed: number
  setQuality: (_quality: StreamQuality) => void
  setPreloadCount: (_count: number) => void
  setVolume: (_volume: number) => void
  setSpokenSpeed: (_speed: number) => void
}

interface DeviceSettingsProviderProps {
  children: React.ReactNode
}

const DeviceSettingsContext = createContext<DeviceSettingsContextType | undefined>(undefined)

/** Playback settings that belong to this device rather than the account */
export function DeviceSettingsProvider({ children }: DeviceSettingsProviderProps) {
  const [quality, setQualityState] = useState<StreamQuality>('High')
  const [preloadCount, setPreloadCountState] = useState(3)
  const [volume, setVolumeState] = useState(1)
  const [spokenSpeed, setSpokenSpeedState] = useState(1)

  useEffect(() => {
    Promise.all([
      preferenceStorage.getItem(QUALITY_KEY),
      preferenceStorage.getItem(PRELOAD_KEY),
      preferenceStorage.getItem(VOLUME_KEY),
      preferenceStorage.getItem(SPOKEN_SPEED_KEY),
    ]).then(([storedQuality, storedPreload, storedVolume, storedSpeed]) => {
      if (storedQuality !== null && qualities.includes(storedQuality as StreamQuality)) {
        setQualityState(storedQuality as StreamQuality)
      }

      if (storedPreload !== null && preloadOptions.includes(Number(storedPreload))) {
        setPreloadCountState(Number(storedPreload))
      }

      const parsedVolume = Number(storedVolume)
      if (storedVolume !== null && parsedVolume >= 0 && parsedVolume <= 1) {
        setVolumeState(parsedVolume)
      }

      if (storedSpeed !== null && PLAYBACK_SPEEDS.includes(Number(storedSpeed))) {
        setSpokenSpeedState(Number(storedSpeed))
      }
    })
  }, [])

  const value = useMemo<DeviceSettingsContextType>(() => ({
    quality,
    preloadCount,
    volume,
    spokenSpeed,
    setQuality: (newQuality) => {
      setQualityState(newQuality)
      preferenceStorage.setItem(QUALITY_KEY, newQuality)
    },
    setPreloadCount: (count) => {
      setPreloadCountState(count)
      preferenceStorage.setItem(PRELOAD_KEY, String(count))
    },
    setVolume: (newVolume) => {
      setVolumeState(newVolume)
      preferenceStorage.setItem(VOLUME_KEY, String(newVolume))
    },
    setSpokenSpeed: (speed) => {
      setSpokenSpeedState(speed)
      preferenceStorage.setItem(SPOKEN_SPEED_KEY, String(speed))
    },
  }), [quality, preloadCount, volume, spokenSpeed])

  return <DeviceSettingsContext.Provider value={value}>{children}</DeviceSettingsContext.Provider>
}

export function useDeviceSettings(): DeviceSettingsContextType {
  const context = useContext(DeviceSettingsContext)

  if (!context) {
    throw new Error('useDeviceSettings must be used within DeviceSettingsProvider')
  }

  return context
}
