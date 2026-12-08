import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { downloadButtonLabel } from '@/helpers/ui/downloadHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { CollectionDownloadStatus } from '@/interfaces/downloads/CollectionDownloadStatus'
import { makeDownloadStyles } from '@/styles/downloadStyles'
import { Text, View } from 'react-native'

interface DownloadButtonProps {
  status: CollectionDownloadStatus
  onPress: () => void
}

/** Download / downloading 3/12 / downloaded, beside Play on an album, playlist or the liked songs */
export default function DownloadButton({ status, onPress }: DownloadButtonProps) {
  const styles = useThemedStyles(makeDownloadStyles)
  const { theme } = useTheme()
  const isDone = status.state === 'downloaded'
  const showCount = status.state === 'downloading' || status.state === 'incomplete'

  return (
    <View style={styles.button}>
      <IconButton
        icon={isDone ? 'downloaded' : 'download'}
        label={downloadButtonLabel(status)}
        colour={status.state === 'none' ? undefined : theme.colours.accent}
        onPress={onPress}
      />
      {showCount && <Text style={styles.buttonCount}>{`${status.downloadedSongs}/${status.totalSongs}`}</Text>}
    </View>
  )
}
