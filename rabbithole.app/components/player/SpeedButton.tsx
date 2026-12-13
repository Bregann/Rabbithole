import { formatSpeed } from '@/helpers/ui/podcastHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text } from 'react-native'

interface SpeedButtonProps {
  speed: number
  large?: boolean
  onPress: () => void
}

/** Shows an episode's playback speed; each press moves to the next speed, wrapping round to the slowest */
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
