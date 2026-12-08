import Cover from '@/components/common/Cover'
import StatusPill from '@/components/requests/StatusPill'
import { shortDate } from '@/helpers/ui/discoverHelper'
import { youTubeDownloadSubtitle, youTubeStatusLabel, youTubeStatusTone } from '@/helpers/ui/youTubeHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { YouTubeDownloadItem } from '@/interfaces/api/requests/GetYouTubeDownloadsDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface YouTubeDownloadRowProps {
  download: YouTubeDownloadItem
}

/** One YouTube link the user saved: what it is and where it's got to */
export default function YouTubeDownloadRow({ download }: YouTubeDownloadRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const label = youTubeStatusLabel(download)

  return (
    <View style={styles.row} accessibilityLabel={`${download.title}, ${label.toLowerCase()}`}>
      <Cover coverArtId={null} imageUrl={download.thumbnailUrl} size={52} radius={4} fallbackIcon={download.itemCount > 1 ? 'playlists' : 'disc'} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{download.title}</Text>
        <Text style={styles.rowMeta} numberOfLines={1}>{`${youTubeDownloadSubtitle(download)} · ${shortDate(download.requestedAt)}`}</Text>
        <StatusPill label={label} tone={youTubeStatusTone(download.status)} />
        {download.status === 'Downloading' && download.progress !== null && (
          <View style={styles.progressTrack}>
            <View style={[styles.progressFill, { width: `${Math.round(download.progress * 100)}%` }]} />
          </View>
        )}
        {download.message !== null && <Text style={styles.rowMessage} numberOfLines={2}>{download.message}</Text>}
      </View>
    </View>
  )
}
