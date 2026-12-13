import { useAuth } from '@/context/authContext'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { usePlayer, usePlayerProgress } from '@/context/playerContext'
import { deviceToControl } from '@/helpers/ui/remoteHelper'
import { notificationHelper } from '@/helpers/ui/notificationHelper'
import { RemoteCommandType } from '@/interfaces/api/enums/RemoteCommandType'
import { RemoteCommandDto } from '@/interfaces/api/remote/RemoteCommandDto'
import { SendRemoteCommandRequest } from '@/interfaces/api/remote/SendRemoteCommandRequest'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { RemoteConnectionStatus } from '@/interfaces/remote/RemoteManager'
import { remoteManager } from '@/remote/remoteManager'
import { createContext, useContext, useEffect, useMemo, useRef, useSyncExternalStore } from 'react'

/** A seek (or drift) bigger than this, against where the last report says the song should be, is reported again */
const POSITION_TOLERANCE_SECONDS = 3

type CommandOptions = Pick<SendRemoteCommandRequest, 'positionSeconds' | 'volume'>

interface RemoteContextType {
  status: RemoteConnectionStatus
  /** The user's other connected devices */
  devices: RemoteDevice[]
  /** The other device the player shows and controls; null when this device is in charge */
  controlled: RemoteDevice | null
  /**
   * A device picked in the device list. Playing here: playback moves there. Otherwise it's controlled from here,
   * or, when it has nothing loaded, this device's queue moves there
   */
  chooseDevice: (_deviceId: string) => void
  /** "This device" picked: playback moves here from the device being controlled */
  chooseThisDevice: () => void
  /** Sends a command to the controlled device */
  command: (_type: RemoteCommandType, _options?: CommandOptions) => void
}

interface RemoteProviderProps {
  children: React.ReactNode
}

const RemoteContext = createContext<RemoteContextType | undefined>(undefined)

const showError = (error: unknown) => notificationHelper.error(error instanceof Error ? error.message : "Couldn't reach that device")

/** Moves this device's queue to another: pause, save the queue where it is, and tell that device to carry on from it */
const moveQueueTo = async (player: ReturnType<typeof usePlayer>, deviceId: string) => {
  if (player.index < 0) {
    return
  }

  try {
    if (player.isPlaying) {
      player.togglePlay()
    }

    await player.saveQueueNow()
    await remoteManager.sendCommand({ targetDeviceId: deviceId, type: 'ResumeQueue' })
    remoteManager.pick(deviceId)
  } catch (error) {
    showError(error)
  }
}

/**
 * Remote control between the user's own devices: connects while signed in, tells the other devices what this one
 * is playing, carries out their commands, and lets this device control or hand over to another
 */
export function RemoteProvider({ children }: RemoteProviderProps) {
  const { user } = useAuth()
  const player = usePlayer()
  const { position } = usePlayerProgress()
  const { volume, setVolume } = useDeviceSettings()
  const remote = useSyncExternalStore(remoteManager.subscribe, remoteManager.getState, remoteManager.getState)
  const username = user?.username ?? null

  // Commands arrive outside render, so they reach the latest player through refs
  const playerRef = useRef(player)
  const positionRef = useRef(position)
  const setVolumeRef = useRef(setVolume)
  const lastReport = useRef({ position: 0, at: 0, isPlaying: false })

  useEffect(() => {
    playerRef.current = player
    positionRef.current = position
    setVolumeRef.current = setVolume
  }, [player, position, setVolume])

  useEffect(() => {
    if (username === null) {
      return
    }

    remoteManager.start()
    return () => remoteManager.stop()
  }, [username])

  const currentSong = player.currentSong
  const isPlaying = player.isPlaying
  const connected = remote.status === 'connected'

  // Tell the other devices when the song, play/pause or volume changes. Playing here takes charge again
  useEffect(() => {
    if (isPlaying) {
      remoteManager.pick(null)
    }

    if (!connected) {
      return
    }

    lastReport.current = { position: positionRef.current, at: Date.now(), isPlaying }
    remoteManager.updateState({ currentSong, isPlaying, positionSeconds: positionRef.current, volume })
  }, [currentSong, isPlaying, volume, connected])

  // ...and after a seek: the others count the position on by themselves, so only a jump needs reporting
  useEffect(() => {
    if (!connected || currentSong === null) {
      return
    }

    const report = lastReport.current
    const expected = report.position + (report.isPlaying ? (Date.now() - report.at) / 1000 : 0)

    if (Math.abs(position - expected) > POSITION_TOLERANCE_SECONDS) {
      lastReport.current = { position, at: Date.now(), isPlaying: report.isPlaying }
      remoteManager.updateState({ currentSong, isPlaying: report.isPlaying, positionSeconds: position, volume })
    }
  }, [position, connected, currentSong, volume])

  // Commands from the user's other devices
  useEffect(() => {
    const handle = (command: RemoteCommandDto) => {
      const current = playerRef.current

      switch (command.type) {
        case 'Play':
          if (!current.isPlaying && current.currentSong !== null) {
            current.togglePlay()
          }
          break
        case 'Pause':
          if (current.isPlaying) {
            current.togglePlay()
          }
          break
        case 'Next':
          current.next()
          break
        case 'Previous':
          current.previous()
          break
        case 'Seek':
          if (command.positionSeconds !== null) {
            current.seek(command.positionSeconds)
          }
          break
        case 'SetVolume':
          if (command.volume !== null) {
            setVolumeRef.current(command.volume)
          }
          break
        case 'TransferOut':
          if (command.toDeviceId !== null) {
            moveQueueTo(current, command.toDeviceId)
          }
          break
        case 'ResumeQueue':
          current.resumeSavedQueue()
            .then((resumed) => (resumed ? undefined : notificationHelper.error('There was nothing to carry on playing')))
            .catch(showError)
          break
      }
    }

    return remoteManager.onCommand(handle)
  }, [])

  const controlled = deviceToControl(remote.devices, remote.pickedDeviceId, isPlaying, currentSong !== null)

  const value = useMemo<RemoteContextType>(() => {
    const send = (request: SendRemoteCommandRequest) => remoteManager.sendCommand(request).catch(showError)

    return {
      status: remote.status,
      devices: remote.devices,
      controlled,
      chooseDevice: (deviceId) => {
        const current = playerRef.current
        const target = remote.devices.find((device) => device.deviceId === deviceId)

        if (target === undefined) {
          return
        }

        if (current.index >= 0 && (current.isPlaying || target.currentSong === null)) {
          moveQueueTo(current, deviceId)
        } else {
          remoteManager.pick(deviceId)
        }
      },
      chooseThisDevice: () => {
        remoteManager.pick(null)

        if (controlled !== null && controlled.currentSong !== null && remote.thisDeviceId !== null) {
          send({ targetDeviceId: controlled.deviceId, type: 'TransferOut', toDeviceId: remote.thisDeviceId })
        }
      },
      command: (type, options) => {
        if (controlled !== null) {
          // Keep showing it after, say, pausing it: a paused device is otherwise only shown when nothing's loaded here
          remoteManager.pick(controlled.deviceId)
          send({ targetDeviceId: controlled.deviceId, type, ...options })
        }
      },
    }
  }, [remote, controlled])

  return <RemoteContext.Provider value={value}>{children}</RemoteContext.Provider>
}

export function useRemote(): RemoteContextType {
  const context = useContext(RemoteContext)

  if (!context) {
    throw new Error('useRemote must be used within RemoteProvider')
  }

  return context
}
