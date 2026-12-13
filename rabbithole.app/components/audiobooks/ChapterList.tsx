import ChapterRow from '@/components/audiobooks/ChapterRow'
import { AudiobookChapterItem } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { View } from 'react-native'

interface ChapterListProps {
  chapters: AudiobookChapterItem[]
  /** The chapter playing now, or -1 */
  currentIndex: number
  onPlay: (_chapter: AudiobookChapterItem) => void
}

export default function ChapterList({ chapters, currentIndex, onPlay }: ChapterListProps) {
  return (
    <View>
      {chapters.map((chapter, index) => (
        <ChapterRow
          key={`${chapter.partId}-${chapter.startSeconds}`}
          chapter={chapter}
          number={index + 1}
          isCurrent={index === currentIndex}
          onPress={() => onPlay(chapter)}
        />
      ))}
    </View>
  )
}
