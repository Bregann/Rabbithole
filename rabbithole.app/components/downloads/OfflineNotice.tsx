import Button from '@/components/common/Button'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeDownloadStyles } from '@/styles/downloadStyles'
import { Text, View } from 'react-native'

interface OfflineNoticeProps {
  /** What still works, or what this page needs: "Showing your downloaded playlists." */
  message: string
  /** Omit when the downloads are already what's shown */
  onShowDownloads?: () => void
}

/** Says Rabbithole can't be reached, above what's downloaded or in place of a page that needs the server */
export default function OfflineNotice({ message, onShowDownloads }: OfflineNoticeProps) {
  const styles = useThemedStyles(makeDownloadStyles)

  return (
    <View style={styles.offline}>
      <View style={styles.offlineText}>
        <Text style={styles.offlineTitle} accessibilityRole="header">You&apos;re offline</Text>
        <Text style={styles.offlineMessage}>{message}</Text>
      </View>
      {onShowDownloads !== undefined && <Button label="Show downloads" icon="downloaded" onPress={onShowDownloads} />}
    </View>
  )
}
