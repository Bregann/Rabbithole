import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Pressable, Text } from 'react-native'

interface TagLinkProps {
  label: string
  accessibilityLabel: string
  onPress: () => void
}

/** A small pill that opens a page, e.g. an album's genre or year */
export default function TagLink({ label, accessibilityLabel, onPress }: TagLinkProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="link"
      accessibilityLabel={accessibilityLabel}
      hitSlop={4}
      style={({ pressed }) => [styles.tagLink, pressed && styles.buttonPressed]}
    >
      <Text style={styles.tagLinkLabel}>{label}</Text>
    </Pressable>
  )
}
