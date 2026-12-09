import Icon from '@/components/common/Icon'
import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { isImageFileName } from '@/helpers/ui/audiobookUploadHelper'
import { formatBytes } from '@/helpers/ui/formatHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PickedUploadFile } from '@/interfaces/uploads/PickedUploadFile'
import { makeAudiobookStyles } from '@/styles/audiobookStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Text, View } from 'react-native'

interface UploadFileRowProps {
  file: PickedUploadFile
  /** Hidden while uploading: the files can't change then */
  onRemove?: () => void
}

/** A chosen file: its name and size, and a button to take it out again */
export default function UploadFileRow({ file, onRemove }: UploadFileRowProps) {
  const styles = useThemedStyles(makeAudiobookStyles)
  const common = useThemedStyles(makeCommonStyles)
  const { theme } = useTheme()

  return (
    <View style={styles.uploadFileRow}>
      <Icon name={isImageFileName(file.name) ? 'disc' : 'volume'} size={18} colour={theme.colours.muted} />
      <View style={common.trackText}>
        <Text style={common.trackTitle} numberOfLines={1}>{file.name}</Text>
        <Text style={styles.uploadFileSize}>{formatBytes(file.sizeBytes).toUpperCase()}{isImageFileName(file.name) ? ' · COVER' : ''}</Text>
      </View>
      {onRemove !== undefined && <IconButton icon="close" label={`Remove ${file.name}`} onPress={onRemove} size={36} iconSize={16} colour={theme.colours.muted} />}
    </View>
  )
}
