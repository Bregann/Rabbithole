import CastButton from '@/components/cast/CastButton'
import CastDevicePicker from '@/components/cast/CastDevicePicker'
import { useCast, useCastDiscovery } from '@/hooks/player/useCast'
import { useState } from 'react'

interface CastControlProps {
  size?: number
  iconSize?: number
}

/** The cast button and its device picker. Renders nothing where casting isn't available (the web app for now) */
export default function CastControl({ size, iconSize }: CastControlProps) {
  const cast = useCast()
  const [open, setOpen] = useState(false)
  useCastDiscovery(open)

  if (!cast.available) {
    return null
  }

  return (
    <>
      <CastButton active={cast.status !== 'idle'} onPress={() => setOpen(true)} size={size} iconSize={iconSize} />
      <CastDevicePicker
        visible={open}
        devices={cast.devices}
        status={cast.status}
        current={cast.device}
        onSelectDevice={(device) => {
          cast.connect(device)
          setOpen(false)
        }}
        onSelectThisDevice={() => {
          cast.disconnect()
          setOpen(false)
        }}
        onClose={() => setOpen(false)}
      />
    </>
  )
}
