import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLyricsStyles } from '@/styles/lyricsStyles'
import { LayoutChangeEvent, Pressable, Text, View } from 'react-native'

interface LyricsLineProps {
  text: string
  /** Synced lines: where it is relative to the song. Plain lyrics have no state */
  state: 'past' | 'active' | 'upcoming' | 'plain'
  large: boolean
  onLayout?: (_event: LayoutChangeEvent) => void
  /** Synced lines jump the song to where the line starts */
  onPress?: () => void
}

export default function LyricsLine({ text, state, large, onLayout, onPress }: LyricsLineProps) {
  const styles = useThemedStyles(makeLyricsStyles)

  // A blank plain line is the gap between verses; a blank synced line is an instrumental break
  if (text.length === 0 && state === 'plain') {
    return <View style={styles.gap} onLayout={onLayout} />
  }

  const style = [
    styles.line,
    large && styles.lineLarge,
    state === 'past' && styles.linePast,
    state === 'active' && styles.lineActive,
    state === 'plain' && styles.linePlain,
  ]

  return (
    <Pressable onPress={onPress} disabled={onPress === undefined} onLayout={onLayout} accessibilityRole={onPress ? 'button' : 'text'}>
      <Text style={style}>{text.length === 0 ? '♪' : text}</Text>
    </Pressable>
  )
}
