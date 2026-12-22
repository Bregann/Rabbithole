import { formatSpeed } from '@/helpers/ui/speedHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text } from 'react-native'

interface SpeedButtonProps {
  speed: number
  large?: boolean
  onPress: () => void
}

/** Shows an episode's or audiobook's playback speed; pressing it opens the speed picker (SpeedControl) */
export default function SpeedButton({ speed, large = false, onPress }: SpeedButtonProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const changed = speed !== 1

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={`Playback speed ${formatSpeed(speed)}. Change speed`}
      style={({ pressed }) => [styles.speedButton, large && styles.speedButtonLarge, changed && styles.speedButtonChanged, pressed && styles.speedButtonPressed]}
    >
      <Text style={[styles.speedLabel, changed && styles.speedLabelChanged]}>{formatSpeed(speed)}</Text>
    </Pressable>
  )
}
