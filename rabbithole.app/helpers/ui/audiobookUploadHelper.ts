import { formatBytes } from '@/helpers/ui/formatHelper'
import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'

// The same lists and limits the API checks (AudioFileExtensions, AudiobookUploadService), so a mistake shows before sending
const AUDIO_EXTENSIONS = ['.mp3', '.m4b', '.m4a', '.mp4', '.aac', '.ogg', '.oga', '.opus', '.flac', '.wav']
const IMAGE_EXTENSIONS = ['.jpg', '.jpeg', '.png', '.webp']
const MAX_FILES = 500
const MAX_AUDIO_FILE_BYTES = 4 * 1024 ** 3
const MAX_COVER_BYTES = 25 * 1024 ** 2
const MAX_BOOK_BYTES = 20 * 1024 ** 3

/** What the picker offers: audio and images */
export const UPLOAD_PICKER_TYPES = ['audio/*', 'image/*']

const extensionOf = (name: string): string => {
  const dot = name.lastIndexOf('.')
  return dot < 0 ? '' : name.slice(dot).toLowerCase()
}

export const isAudioFileName = (name: string): boolean => AUDIO_EXTENSIONS.includes(extensionOf(name))

export const isImageFileName = (name: string): boolean => IMAGE_EXTENSIONS.includes(extensionOf(name))

/** Audio files in name order (as the library sorts them), with the cover last */
export const sortUploadFiles = (files: PickedUploadFile[]): PickedUploadFile[] =>
  [...files].sort((a, b) => {
    const coverOrder = Number(isImageFileName(a.name)) - Number(isImageFileName(b.name))
    return coverOrder !== 0 ? coverOrder : a.name.localeCompare(b.name, undefined, { numeric: true, sensitivity: 'base' })
  })

/** Adds newly picked files, leaving out any already chosen under the same name */
export const addUploadFiles = (chosen: PickedUploadFile[], picked: PickedUploadFile[]): PickedUploadFile[] => {
  const names = new Set(chosen.map((file) => file.name.toLowerCase()))
  return sortUploadFiles([...chosen, ...picked.filter((file) => !names.has(file.name.toLowerCase()))])
}

/** What's wrong with the book before it's sent, in words to show; null when it can go */
export const uploadProblem = (title: string, author: string, files: PickedUploadFile[]): string | null => {
  if (title.trim() === '' || author.trim() === '') {
    return "Add the book's title and author"
  }

  const audio = files.filter((file) => isAudioFileName(file.name))

  if (audio.length === 0) {
    return "Add the book's audio files"
  }

  if (files.length > MAX_FILES) {
    return `A book can have at most ${MAX_FILES} files`
  }

  const other = files.find((file) => !isAudioFileName(file.name) && !isImageFileName(file.name))

  if (other !== undefined) {
    return `${other.name} isn't an audio file or a cover image`
  }

  if (files.length - audio.length > 1) {
    return 'Add at most one cover image'
  }

  const tooBig = files.find((file) => file.sizeBytes > (isImageFileName(file.name) ? MAX_COVER_BYTES : MAX_AUDIO_FILE_BYTES))

  if (tooBig !== undefined) {
    return `${tooBig.name} is too big`
  }

  return totalBytes(files) > MAX_BOOK_BYTES ? 'That book is too big to upload' : null
}

export const totalBytes = (files: PickedUploadFile[]): number => files.reduce((sum, file) => sum + file.sizeBytes, 0)

/** "3 FILES · 1.2 GB" */
export const uploadFilesMeta = (files: PickedUploadFile[]): string =>
  `${files.length} ${files.length === 1 ? 'FILE' : 'FILES'} · ${formatBytes(totalBytes(files)).toUpperCase()}`

/** "UPLOADING 2 OF 12 · 340 MB OF 1.2 GB" */
export const uploadProgressLabel = (fileNumber: number, fileCount: number, sentBytes: number, total: number): string =>
  `UPLOADING ${fileNumber} OF ${fileCount} · ${formatBytes(sentBytes).toUpperCase()} OF ${formatBytes(total).toUpperCase()}`
