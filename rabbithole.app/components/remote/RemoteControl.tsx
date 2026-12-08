import RemoteDevicePicker from '@/components/remote/RemoteDevicePicker'
import RemoteDevicesButton from '@/components/remote/RemoteDevicesButton'
import { usePlayer } from '@/context/playerContext'
import { useRemote } from '@/context/remoteContext'
import { useState } from 'react'

interface RemoteControlProps {
  size?: number
  iconSize?: number
}

/** The "Your devices" button and its list. Renders nothing until another of the user's devices is connected */
export default function RemoteControl({ size, iconSize }: RemoteControlProps) {
  const remote = useRemote()
  const player = usePlayer()
  const [open, setOpen] = useState(false)

  if (remote.devices.length === 0) {
    return null
  }

  return (
    <>
      <RemoteDevicesButton active={remote.controlled !== null} onPress={() => setOpen(true)} size={size} iconSize={iconSize} />
      <RemoteDevicePicker
        visible={open}
        devices={remote.devices}
        controlledId={remote.controlled?.deviceId ?? null}
        thisSong={player.currentSong}
        thisIsPlaying={player.isPlaying}
        onSelectDevice={(deviceId) => {
          remote.chooseDevice(deviceId)
          setOpen(false)
        }}
        onSelectThisDevice={() => {
          remote.chooseThisDevice()
          setOpen(false)
        }}
        onClose={() => setOpen(false)}
      />
    </>
  )
}
