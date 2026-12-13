import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { Text, View } from 'react-native'

interface MissingSongRowProps {
  title: string
  artistName: string
  albumName: string | null
  durationSeconds: number | null
  coverUrl: string | null
  /** Set when the server has Lidarr: opens a request for the song's album */
  onRequest?: () => void
}

/** A song ListenBrainz picked that the library doesn't have, so it can't be played */
export default function MissingSongRow({ title, artistName, albumName, durationSeconds, coverUrl, onRequest }: MissingSongRowProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeDiscoverStyles)
  const { isDesktop } = useResponsive()

  return (
    <View style={styles.missingRow} accessibilityLabel={`${title} by ${artistName}, not in your library`}>
      {/* Empty columns keep it lined up with the library's rows above (number, favourite and "..." buttons) */}
      <View style={styles.missingIndexColumn} />
      <Cover coverArtId={null} imageUrl={coverUrl} size={40} radius={3} style={styles.missingCover} />
      <View style={commonStyles.trackText}>
        <Text style={styles.missingTitle} numberOfLines={1}>{title}</Text>
        <Text style={styles.missingArtist} numberOfLines={1}>{artistName}</Text>
      </View>
      {isDesktop && <Text style={commonStyles.trackAlbum} numberOfLines={1}>{albumName ?? ''}</Text>}
      {isDesktop && <View style={styles.missingButtonColumn} />}
      <Text style={commonStyles.trackDuration}>{durationSeconds !== null ? formatDuration(durationSeconds) : ''}</Text>
      {onRequest !== undefined
        ? <IconButton icon="download" label={albumName !== null ? `Request ${albumName}, the album with ${title}` : `Request the album with ${title}`} onPress={onRequest} size={32} iconSize={18} />
        : <View style={styles.missingButtonColumn} />}
    </View>
  )
}
