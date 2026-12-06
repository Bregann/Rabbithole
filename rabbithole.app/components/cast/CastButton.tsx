import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'

interface CastButtonProps {
  /** True while connecting to or playing on a device */
  active: boolean
  onPress: () => void
  size?: number
  iconSize?: number
}

export default function CastButton({ active, onPress, size, iconSize }: CastButtonProps) {
  const { theme } = useTheme()

  return (
    <IconButton
      icon="cast"
      label={active ? 'Playing on another device' : 'Play on a speaker or TV'}
      onPress={onPress}
      size={size}
      iconSize={iconSize}
      colour={active ? theme.colours.accent : theme.colours.muted}
    />
  )
}
