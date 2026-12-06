import Icon from '@/components/common/Icon'
import Slider from '@/components/common/Slider'
import { useTheme } from '@/context/themeContext'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { View } from 'react-native'

interface VolumeControlProps {
  volume: number
  onChange: (_volume: number) => void
  onChanging: (_volume: number) => void
}

export default function VolumeControl({ volume, onChange, onChanging }: VolumeControlProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.volume}>
      <Icon name={volume === 0 ? 'volumeMute' : 'volume'} size={20} colour={theme.colours.muted} />
      <Slider label="Volume" value={volume} fill="text" onChange={onChange} onChanging={onChanging} />
    </View>
  )
}
