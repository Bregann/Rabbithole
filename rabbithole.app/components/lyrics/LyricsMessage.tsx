import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeLyricsStyles } from '@/styles/lyricsStyles'
import { Text, View } from 'react-native'

interface LyricsMessageProps {
  title: string
  message: string
}

/** Instead of lyrics: none found, an instrumental */
export default function LyricsMessage({ title, message }: LyricsMessageProps) {
  const styles = useThemedStyles(makeLyricsStyles)

  return (
    <View style={styles.message}>
      <Text style={styles.messageTitle}>{title}</Text>
      <Text style={styles.messageText}>{message}</Text>
    </View>
  )
}
