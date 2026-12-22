import SpeedButton from '@/components/player/SpeedButton'
import SpeedModal from '@/components/player/SpeedModal'
import { useState } from 'react'

interface SpeedControlProps {
  speed: number
  large?: boolean
  onChange: (_speed: number) => void
}

/** The speed button, which opens the speed picker */
export default function SpeedControl({ speed, large, onChange }: SpeedControlProps) {
  const [open, setOpen] = useState(false)

  return (
    <>
      <SpeedButton speed={speed} large={large} onPress={() => setOpen(true)} />
      {open && <SpeedModal speed={speed} onChange={onChange} onClose={() => setOpen(false)} />}
    </>
  )
}
