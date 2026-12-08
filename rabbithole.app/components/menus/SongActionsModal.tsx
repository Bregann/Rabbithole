import ActionsMenu from '@/components/menus/ActionsMenu'
import MenuItem from '@/components/menus/MenuItem'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { MenuAnchor } from '@/interfaces/MenuAnchor'

interface SongActionsModalProps {
  song: SongItem
  anchor: MenuAnchor | null
  canRemoveFromPlaylist: boolean
  canRemoveFromQueue: boolean
  onPlayNext: () => void
  onAddToQueue: () => void
  onAddToPlaylist: () => void
  onStartRadio: () => void
  onGoToRadio: () => void
  onGoToAlbum: () => void
  onGoToArtist: () => void
  onRemoveFromPlaylist: () => void
  onRemoveFromQueue: () => void
  onNotForMe: () => void
  onClose: () => void
}

export default function SongActionsModal(props: SongActionsModalProps) {
  const { song } = props

  return (
    <ActionsMenu
      anchor={props.anchor}
      title={song.title}
      subtitle={`${song.artistName} · ${song.albumName}`}
      coverArtId={song.coverArtId}
      onClose={props.onClose}
    >
      {(compact) => (
        <>
          <MenuItem compact={compact} icon="playNext" label="Play next" onPress={props.onPlayNext} />
          <MenuItem compact={compact} icon="addToQueue" label="Add to queue" onPress={props.onAddToQueue} />
          <MenuItem compact={compact} icon="playlists" label="Add to playlist" onPress={props.onAddToPlaylist} />
          <MenuItem compact={compact} icon="radio" label="Start radio" onPress={props.onStartRadio} />
          <MenuItem compact={compact} icon="queue" label="Go to radio" onPress={props.onGoToRadio} />
          {song.albumId !== null && <MenuItem compact={compact} icon="disc" label="Go to album" onPress={props.onGoToAlbum} />}
          {song.artistId !== null && <MenuItem compact={compact} icon="person" label="Go to artist" onPress={props.onGoToArtist} />}
          {props.canRemoveFromQueue && (
            <MenuItem compact={compact} icon="close" label="Remove from queue" onPress={props.onRemoveFromQueue} destructive />
          )}
          {props.canRemoveFromPlaylist && (
            <MenuItem compact={compact} icon="trash" label="Remove from this playlist" onPress={props.onRemoveFromPlaylist} destructive />
          )}
          <MenuItem compact={compact} icon="block" label="Not for me" onPress={props.onNotForMe} destructive />
        </>
      )}
    </ActionsMenu>
  )
}
