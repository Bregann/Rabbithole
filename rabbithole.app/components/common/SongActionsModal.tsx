import Cover from '@/components/common/Cover'
import MenuItem from '@/components/common/MenuItem'
import ModalSheet from '@/components/common/ModalSheet'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Text, View } from 'react-native'

interface SongActionsModalProps {
  song: SongItem
  canRemoveFromPlaylist: boolean
  onPlayNext: () => void
  onAddToQueue: () => void
  onAddToPlaylist: () => void
  onGoToAlbum: () => void
  onGoToArtist: () => void
  onRemoveFromPlaylist: () => void
  onClose: () => void
}

export default function SongActionsModal(props: SongActionsModalProps) {
  const { song } = props
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <ModalSheet visible onClose={props.onClose}>
      <View style={styles.menuHeader}>
        <Cover coverArtId={song.coverArtId} size={48} radius={3} />
        <View style={styles.trackText}>
          <Text style={styles.listRowTitle} numberOfLines={1}>{song.title}</Text>
          <Text style={styles.trackArtist} numberOfLines={1}>{`${song.artistName} · ${song.albumName}`}</Text>
        </View>
      </View>
      <View>
        <MenuItem icon="playNext" label="Play next" onPress={props.onPlayNext} />
        <MenuItem icon="addToQueue" label="Add to queue" onPress={props.onAddToQueue} />
        <MenuItem icon="playlists" label="Add to playlist" onPress={props.onAddToPlaylist} />
        {song.albumId !== null && <MenuItem icon="disc" label="Go to album" onPress={props.onGoToAlbum} />}
        {song.artistId !== null && <MenuItem icon="person" label="Go to artist" onPress={props.onGoToArtist} />}
        {props.canRemoveFromPlaylist && <MenuItem icon="trash" label="Remove from this playlist" onPress={props.onRemoveFromPlaylist} destructive />}
      </View>
    </ModalSheet>
  )
}
