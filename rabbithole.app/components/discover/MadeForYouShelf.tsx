import MadeForYouTile from '@/components/discover/MadeForYouTile'
import MediaCollection from '@/components/media/MediaCollection'
import { madeForYouCoverLabel, madeForYouCoverVariant, madeForYouSubtitle } from '@/helpers/ui/discoverHelper'
import { MadeForYouPlaylistItem } from '@/interfaces/api/discover/GetDiscoverDto'

interface MadeForYouShelfProps {
  playlists: MadeForYouPlaylistItem[]
  /** Fixed width on phone shelves; omit to fill a grid cell */
  tileWidth?: number
  /** One row on the desktop grid, as Home's other shelves */
  singleRow?: boolean
  onOpen: (_playlistId: string) => void
}

export default function MadeForYouShelf({ playlists, tileWidth, singleRow, onOpen }: MadeForYouShelfProps) {
  return (
    <MediaCollection shelfOnPhone singleRow={singleRow}>
      {playlists.map((playlist) => (
        <MadeForYouTile
          key={playlist.id}
          title={playlist.name}
          subtitle={madeForYouSubtitle(playlist.kind, playlist.createdAt)}
          coverLabel={madeForYouCoverLabel(playlist.kind)}
          coverVariant={madeForYouCoverVariant(playlist.kind)}
          width={tileWidth}
          onPress={() => onOpen(playlist.id)}
        />
      ))}
    </MediaCollection>
  )
}
