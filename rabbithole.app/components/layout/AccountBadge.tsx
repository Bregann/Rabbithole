import { getInitial } from '@/helpers/ui/greetingHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLayoutStyles } from '@/styles/layoutStyles'
import { Pressable, Text } from 'react-native'

interface AccountBadgeProps {
  username: string
  size?: number
  onPress: () => void
}

export default function AccountBadge({ username, size = 36, onPress }: AccountBadgeProps) {
  const styles = useThemedStyles(makeLayoutStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      accessibilityLabel={`Account and settings for ${username}`}
      style={[styles.avatar, { width: size, height: size, borderRadius: size / 2 }]}
    >
      <Text style={styles.avatarLabel}>{getInitial(username)}</Text>
    </Pressable>
  )
}
