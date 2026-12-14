import { formatDuration } from '@/helpers/ui/formatHelper'
import { chapterStartLabel } from '@/helpers/ui/audiobookHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { AudiobookChapterItem } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { Pressable, Text, View } from 'react-native'

interface ChapterRowProps {
  chapter: AudiobookChapterItem
  number: number
  isCurrent: boolean
  onPress: () => void
}

/** A chapter: its number, title, where it starts in the book and how long it is. Pressing plays from it */
export default function ChapterRow({ chapter, number, isCurrent, onPress }: ChapterRowProps) {
  const styles = useThemedStyles(makeAudiobookStyles)

  return (
    <Pressable
      onPress={onPress}
      accessibilityRole="button"
      // Named by what it shows (number, title, times), so the name matches what's on screen
      accessibilityHint="Plays the book from this chapter"
      // accessibilityState for Android; React Native Web only reads the aria props
      accessibilityState={{ selected: isCurrent }}
      aria-current={isCurrent ? 'true' : undefined}
      style={({ pressed }) => [styles.chapterRow, pressed && styles.chapterRowPressed]}
    >
      <Text style={[styles.chapterNumber, isCurrent && styles.chapterTitleCurrent]}>{String(number).padStart(2, '0')}</Text>
      <Text style={[styles.chapterTitle, isCurrent && styles.chapterTitleCurrent]} numberOfLines={1}>{chapter.title}</Text>
      <View style={styles.chapterTimes}>
        <Text style={styles.chapterTime}>{chapterStartLabel(chapter)}</Text>
        <Text style={styles.chapterDuration}>{formatDuration(chapter.durationSeconds)}</Text>
      </View>
    </Pressable>
  )
}
