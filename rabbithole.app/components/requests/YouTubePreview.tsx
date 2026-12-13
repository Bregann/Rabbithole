import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import { youTubeInfoMeta } from '@/helpers/ui/youTubeHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GetYouTubeInfoDto } from '@/interfaces/api/requests/GetYouTubeInfoDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface YouTubePreviewProps {
  info: GetYouTubeInfoDto
  downloading: boolean
  onDownload: () => void
}

/** What a pasted link is, with the button that saves it */
export default function YouTubePreview({ info, downloading, onDownload }: YouTubePreviewProps) {
  const styles = useThemedStyles(makeRequestStyles)

  return (
    <View style={styles.youTubePreview}>
      <Cover coverArtId={null} imageUrl={info.thumbnailUrl} size={64} radius={4} fallbackIcon={info.isPlaylist ? 'playlists' : 'disc'} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={2}>{info.title}</Text>
        {info.channel !== null && <Text style={styles.rowMessage} numberOfLines={1}>{info.channel}</Text>}
        <Text style={styles.rowMeta} numberOfLines={1}>{youTubeInfoMeta(info).toUpperCase()}</Text>
      </View>
      <Button label="Download" variant="primary" icon="download" loading={downloading} onPress={onDownload} />
    </View>
  )
}
