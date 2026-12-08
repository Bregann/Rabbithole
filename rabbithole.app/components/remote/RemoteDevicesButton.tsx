import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'

interface RemoteDevicesButtonProps {
  /** True while controlling another device */
  active: boolean
  onPress: () => void
  size?: number
  iconSize?: number
}

export default function RemoteDevicesButton({ active, onPress, size, iconSize }: RemoteDevicesButtonProps) {
  const { theme } = useTheme()

  return (
    <IconButton
      icon="devices"
      label={active ? 'Controlling another device' : 'Your devices'}
      onPress={onPress}
      size={size}
      iconSize={iconSize}
      colour={active ? theme.colours.accent : theme.colours.muted}
    />
  )
}
