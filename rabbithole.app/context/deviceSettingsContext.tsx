import { preferenceStorage } from '@/helpers/storage'
import { clampSpeed, isValidSpeed } from '@/helpers/ui/speedHelper'
import { volumeModes } from '@/helpers/ui/volumeHelper'
import { StreamQuality } from '@/interfaces/api/enums/StreamQuality'
import { VolumeMode } from '@/interfaces/player/VolumeMode'
import { createContext, useContext, useEffect, useMemo, useState } from 'react'

const QUALITY_KEY = 'rabbithole_stream_quality'
const PRELOAD_KEY = 'rabbithole_preload_count'
const VOLUME_KEY = 'rabbithole_volume'
const VOLUME_MODE_KEY = 'rabbithole_volume_mode'
const DISCORD_KEY = 'rabbithole_discord_presence'
const SPOKEN_SPEED_KEY = 'rabbithole_spoken_speed'

export const preloadOptions = [0, 3, 5, 10]
const qualities: StreamQuality[] = ['Original', 'High', 'Medium', 'Low']

interface DeviceSettingsContextType {
  quality: StreamQuality
  /** How many upcoming songs to download ahead of time */
  preloadCount: number
  volume: number
  /** Volume levelling: how loud songs are evened out to */
  volumeMode: VolumeMode
  /** Show what's playing on Discord (desktop app only); off until turned on */
  discordPresence: boolean
  /** Playback speed for podcast episodes; songs always play at normal speed */
  spokenSpeed: number
  setQuality: (_quality: StreamQuality) => void
  setPreloadCount: (_count: number) => void
  setVolume: (_volume: number) => void
  setVolumeMode: (_mode: VolumeMode) => void
  setDiscordPresence: (_enabled: boolean) => void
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
  const [volumeMode, setVolumeModeState] = useState<VolumeMode>('Normal')
  const [discordPresence, setDiscordPresenceState] = useState(false)
  const [spokenSpeed, setSpokenSpeedState] = useState(1)

  useEffect(() => {
    Promise.all([
      preferenceStorage.getItem(QUALITY_KEY),
      preferenceStorage.getItem(PRELOAD_KEY),
      preferenceStorage.getItem(VOLUME_KEY),
      preferenceStorage.getItem(DISCORD_KEY),
      preferenceStorage.getItem(SPOKEN_SPEED_KEY),
      preferenceStorage.getItem(VOLUME_MODE_KEY),
    ]).then(([storedQuality, storedPreload, storedVolume, storedDiscord, storedSpeed, storedVolumeMode]) => {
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

      if (storedVolumeMode !== null && volumeModes.includes(storedVolumeMode as VolumeMode)) {
        setVolumeModeState(storedVolumeMode as VolumeMode)
      }

      setDiscordPresenceState(storedDiscord === 'true')
      if (storedSpeed !== null && isValidSpeed(Number(storedSpeed))) {
        setSpokenSpeedState(clampSpeed(Number(storedSpeed)))
      }
    })
  }, [])

  const value = useMemo<DeviceSettingsContextType>(() => ({
    quality,
    preloadCount,
    volume,
    volumeMode,
    discordPresence,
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
    setVolumeMode: (mode) => {
      setVolumeModeState(mode)
      preferenceStorage.setItem(VOLUME_MODE_KEY, mode)
    },
    setDiscordPresence: (enabled) => {
      setDiscordPresenceState(enabled)
      preferenceStorage.setItem(DISCORD_KEY, String(enabled))
    },
    setSpokenSpeed: (speed) => {
      const kept = clampSpeed(speed)
      setSpokenSpeedState(kept)
      preferenceStorage.setItem(SPOKEN_SPEED_KEY, String(kept))
    },
  }), [quality, preloadCount, volume, volumeMode, discordPresence, spokenSpeed])

  return <DeviceSettingsContext.Provider value={value}>{children}</DeviceSettingsContext.Provider>
}

export function useDeviceSettings(): DeviceSettingsContextType {
  const context = useContext(DeviceSettingsContext)

  if (!context) {
    throw new Error('useDeviceSettings must be used within DeviceSettingsProvider')
  }

  return context
}
