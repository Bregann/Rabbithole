import { usePlayer } from '@/context/playerContext'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { AudiobookChapterItem, GetAudiobookDto } from '@/interfaces/api/audiobooks/GetAudiobookDto'
import { SetAudiobookFinishedRequest } from '@/interfaces/api/audiobooks/SetAudiobookFinishedRequest'

/** Playing a book from where the listener left it or from a chapter, and marking it finished */
export function useAudiobookActions() {
  const { play, togglePlay, seek, currentSong, isPlaying } = usePlayer()

  const setFinished = useMutationPost<SetAudiobookFinishedRequest, void>({
    url: '/api/Audiobooks/SetFinished',
    invalidateQueries: [[QueryKeys.Audiobooks], [QueryKeys.Audiobook]],
  })

  // The whole book goes in the queue, so one part runs on into the next
  const playFrom = (book: GetAudiobookDto, partId: string, startSeconds: number) => {
    const index = Math.max(0, book.parts.findIndex((part) => part.id === partId))
    play(book.parts, index, { kind: 'audiobook', id: String(book.id), name: book.title }, { startSeconds })
  }

  return {
    /** True while one of this book's parts is the current song */
    isPlayingBook: (book: GetAudiobookDto) => currentSong?.audiobookId === book.id,
    /** Resumes the book where the listener left it (or starts it); the book already playing just pauses or resumes */
    playBook: (book: GetAudiobookDto) => {
      if (currentSong?.audiobookId === book.id) {
        togglePlay()
        return
      }

      if (book.parts.length > 0) {
        playFrom(book, book.resumePartId ?? book.parts[0].id, book.resumePartId !== null ? book.resumePositionSeconds : 0)
      }
    },
    /** A chapter in the part already playing is a seek; any other starts the book from it */
    playChapter: (book: GetAudiobookDto, chapter: AudiobookChapterItem) => {
      if (currentSong?.id === chapter.partId) {
        seek(chapter.startSeconds)

        if (!isPlaying) {
          togglePlay()
        }

        return
      }

      playFrom(book, chapter.partId, chapter.startSeconds)
    },
    toggleFinished: (book: GetAudiobookDto) => setFinished.mutate({ audiobookId: book.id, isFinished: !book.isFinished }),
    isSettingFinished: setFinished.isPending,
  }
}
