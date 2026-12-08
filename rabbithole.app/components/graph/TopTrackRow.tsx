import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { TopTrackItem } from '@/interfaces/api/discover/GetArtistTopTracksDto'
import { makeGraphStyles } from '@/styles/graphStyles'
import { Text, View } from 'react-native'

interface TopTrackRowProps {
  track: TopTrackItem
  playing: boolean
  onTogglePreview: () => void
  /** Request the track's album; absent when requests aren't set up */
  onRequestAlbum?: () => void
}

/** One of an artist's top tracks on Deezer, with a 30 second preview and a request for its album */
export default function TopTrackRow({ track, playing, onTogglePreview, onRequestAlbum }: TopTrackRowProps) {
  const styles = useThemedStyles(makeGraphStyles)

  return (
    <View style={styles.track}>
      <IconButton
        icon={playing ? 'stop' : 'play'}
        label={playing ? `Stop the preview of ${track.title}` : `Preview ${track.title}`}
        onPress={onTogglePreview}
        size={34}
        iconSize={16}
        disabled={!track.hasPreview}
      />
      <Cover coverArtId={null} imageUrl={track.coverUrl} size={36} radius={3} />
      <View style={styles.trackText}>
        <Text style={[styles.trackTitle, playing && styles.trackTitlePlaying]} numberOfLines={1}>{track.title}</Text>
        <Text style={styles.trackMeta} numberOfLines={1}>{track.hasPreview ? `${track.albumTitle ?? ''} · ${formatDuration(track.durationSeconds)}` : 'NO PREVIEW'}</Text>
      </View>
      {onRequestAlbum !== undefined && (
        <IconButton
          icon="download"
          label={track.albumTitle !== null ? `Request ${track.albumTitle}, the album with ${track.title}` : `Request the album with ${track.title}`}
          onPress={onRequestAlbum}
          size={34}
          iconSize={16}
        />
      )}
    </View>
  )
}
