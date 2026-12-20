import ActionsMenu from '@/components/menus/ActionsMenu'
import MenuItem from '@/components/menus/MenuItem'
import { CollectionRef } from '@/interfaces/CollectionRef'

interface CollectionActionsModalProps {
  collection: CollectionRef
  onPlay: () => void
  onShuffle: () => void
  onPlayNext: () => void
  onAddToQueue: () => void
  onAddToPlaylist: () => void
  onStartRadio: () => void
  onGoToRadio: () => void
  /** Playlists: the playlist as a radio station, with the host between the songs */
  onTuneIn: () => void
  onGoToArtist: () => void
  /** Albums and playlists, where downloads work: null hides it */
  download: { isDownloaded: boolean, onPress: () => void } | null
  onNotForMe: () => void
  onClose: () => void
}

/**
 * Actions on a whole album, playlist or artist (an artist's are its popular songs, as on its page).
 * Radio is for albums and artists only: a playlist is already a mix, so it's tuned in to as a station instead.
 * "Not for me" is for artists: an album is a pick of songs, so those are marked one at a time
 */
export default function CollectionActionsModal(props: CollectionActionsModalProps) {
  const { collection } = props
  const isArtist = collection.kind === 'artist'
  const hasArtist = collection.kind === 'album' && collection.artistId !== undefined && collection.artistId !== null

  return (
    <ActionsMenu
      anchor={collection.anchor ?? null}
      title={collection.name}
      subtitle={collection.subtitle}
      coverArtId={collection.coverArtId}
      round={isArtist}
      fallbackIcon={isArtist ? 'person' : collection.kind === 'playlist' ? 'playlists' : 'disc'}
      onClose={props.onClose}
    >
      {(compact) => (
        <>
          <MenuItem compact={compact} icon="play" label={isArtist ? 'Play popular songs' : 'Play'} onPress={props.onPlay} />
          <MenuItem compact={compact} icon="shuffle" label="Shuffle" onPress={props.onShuffle} />
          <MenuItem compact={compact} icon="playNext" label="Play next" onPress={props.onPlayNext} />
          <MenuItem compact={compact} icon="addToQueue" label="Add to queue" onPress={props.onAddToQueue} />
          <MenuItem compact={compact} icon="playlists" label="Add to playlist" onPress={props.onAddToPlaylist} />
          {collection.kind !== 'playlist' && <MenuItem compact={compact} icon="radio" label="Start radio" onPress={props.onStartRadio} />}
          {collection.kind !== 'playlist' && <MenuItem compact={compact} icon="queue" label="Go to radio" onPress={props.onGoToRadio} />}
          {collection.kind === 'playlist' && <MenuItem compact={compact} icon="radio" label="Tune in" onPress={props.onTuneIn} />}
          {props.download !== null && (
            <MenuItem
              compact={compact}
              icon={props.download.isDownloaded ? 'trash' : 'download'}
              label={props.download.isDownloaded ? 'Remove download' : 'Download'}
              onPress={props.download.onPress}
            />
          )}
          {hasArtist && <MenuItem compact={compact} icon="person" label="Go to artist" onPress={props.onGoToArtist} />}
          {isArtist && <MenuItem compact={compact} icon="block" label="Not for me" onPress={props.onNotForMe} destructive />}
        </>
      )}
    </ActionsMenu>
  )
}
