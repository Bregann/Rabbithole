import LyricsLine from '@/components/lyrics/LyricsLine'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { LyricsLineItem } from '@/interfaces/api/lyrics/GetLyricsDto'
import { makeLyricsStyles } from '@/styles/lyricsStyles'
import { Text } from 'react-native'
import { ScrollView } from 'react-native-gesture-handler'

interface PlainLyricsProps {
  lines: LyricsLineItem[]
  sourceLabel: string
  large: boolean
}

/** Lyrics without times: all of them at once, to scroll through */
export default function PlainLyrics({ lines, sourceLabel, large }: PlainLyricsProps) {
  const styles = useThemedStyles(makeLyricsStyles)

  return (
    <ScrollView style={styles.scroll} contentContainerStyle={[styles.content, { paddingVertical: 8 }]} showsVerticalScrollIndicator={false}>
      {lines.map((line, index) => (
        <LyricsLine key={index} text={line.text} state="plain" large={large} />
      ))}
      <Text style={styles.footer}>{`NOT SYNCED · ${sourceLabel}`}</Text>
    </ScrollView>
  )
}
