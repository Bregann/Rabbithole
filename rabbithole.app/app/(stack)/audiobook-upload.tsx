import UploadFileRow from '@/components/audiobooks/UploadFileRow'
import UploadProgressBar from '@/components/audiobooks/UploadProgressBar'
import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import TextField from '@/components/common/TextField'
import BackButton from '@/components/library/BackButton'
import { UPLOAD_PICKER_TYPES, addUploadFiles, uploadFilesMeta, uploadProblem, uploadProgressLabel } from '@/helpers/ui/audiobookUploadHelper'
import { useAudiobookUpload } from '@/hooks/audiobooks/useAudiobookUpload'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { makePageStyles } from '@/styles/pageStyles'
import * as DocumentPicker from 'expo-document-picker'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

export default function AudiobookUploadScreen() {
  const styles = useThemedStyles(makePageStyles)
  const audiobookStyles = useThemedStyles(makeAudiobookStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { upload, cancel, progress, isUploading } = useAudiobookUpload()
  const [title, setTitle] = useState('')
  const [author, setAuthor] = useState('')
  const [files, setFiles] = useState<PickedUploadFile[]>([])
  const problem = uploadProblem(title, author, files)
  const section = isDesktop ? styles.section : styles.sectionCompact

  // The picker copies each file into the cache, so Android's content:// files can be read a chunk at a time
  const chooseFiles = async () => {
    const picked = await DocumentPicker.getDocumentAsync({ type: UPLOAD_PICKER_TYPES, multiple: true, copyToCacheDirectory: true })

    if (picked.canceled) {
      return
    }

    setFiles((current) => addUploadFiles(current, picked.assets.map((asset) => ({ name: asset.name, sizeBytes: asset.size ?? 0, uri: asset.uri, file: asset.file }))))
  }

  const startUpload = async () => {
    const result = await upload(title.trim(), author.trim(), files)

    if (result === null) {
      return
    }

    if (result.audiobookId !== null) {
      router.replace({ pathname: '/audiobook/[id]', params: { id: String(result.audiobookId) } })
    } else {
      router.replace('/audiobooks')
    }
  }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]} keyboardShouldPersistTaps="handled">
      <BackButton />
      <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Upload an audiobook</Text>
      <Text style={audiobookStyles.uploadHint}>
        Add the book&apos;s audio files (MP3, M4B, M4A, FLAC, Ogg and the like) and a cover image if you have one. Each file is
        checked before the book goes into the library.
      </Text>

      <View style={[section, audiobookStyles.uploadForm]}>
        <TextField label="Title" value={title} onChangeText={setTitle} editable={!isUploading} placeholder="The Lantern Keeper" />
        <TextField label="Author" value={author} onChangeText={setAuthor} editable={!isUploading} placeholder="Ada Wren" />
      </View>

      <View style={section}>
        <SectionHeader title="Files" />
        <View style={audiobookStyles.uploadForm}>
          {files.length > 0 && <Text style={audiobookStyles.uploadFileSize}>{uploadFilesMeta(files)}</Text>}
          <View>
            {files.map((file) => (
              <UploadFileRow
                key={file.name}
                file={file}
                onRemove={isUploading ? undefined : () => setFiles((current) => current.filter((item) => item.name !== file.name))}
              />
            ))}
          </View>
          {!isUploading && <Button label={files.length === 0 ? 'Choose files' : 'Add more files'} icon="plus" onPress={chooseFiles} style={audiobookStyles.uploadChooseButton} />}
        </View>
      </View>

      <View style={[section, audiobookStyles.uploadForm]}>
        {progress !== null && (
          <UploadProgressBar
            fraction={progress.totalBytes > 0 ? progress.sentBytes / progress.totalBytes : 0}
            label={progress.finishing ? 'CHECKING THE FILES AND ADDING THE BOOK' : uploadProgressLabel(progress.fileNumber, progress.fileCount, progress.sentBytes, progress.totalBytes)}
          />
        )}
        <View style={audiobookStyles.uploadActions}>
          <Button label="Upload" variant="primary" icon="arrowUp" loading={isUploading} disabled={problem !== null || isUploading} onPress={startUpload} />
          {isUploading && progress?.finishing !== true && <Button label="Cancel" onPress={cancel} />}
          {!isUploading && problem !== null && files.length > 0 && <Text style={audiobookStyles.uploadProblem}>{problem}</Text>}
        </View>
      </View>
    </ScrollView>
  )
}
