import TopArtistTile from '@/components/discover/TopArtistTile'
import MediaCollection from '@/components/media/MediaCollection'
import { listensLabel } from '@/helpers/ui/discoverHelper'
import { TopArtistItem } from '@/interfaces/api/discover/GetDiscoverDto'

interface TopArtistsShelfProps {
  artists: TopArtistItem[]
  /** Fixed width on phone shelves; omit to fill a grid cell */
  tileWidth?: number
  /** One row on the desktop grid, as Home's other shelves */
  singleRow?: boolean
  /** Only called for artists the library has */
  onOpenArtist: (_artistId: string) => void
  /** For artists the library doesn't have, when the artist graph is set up */
  onExploreArtist?: (_artistName: string) => void
}

export default function TopArtistsShelf({ artists, tileWidth, singleRow, onOpenArtist, onExploreArtist }: TopArtistsShelfProps) {
  return (
    <MediaCollection shelfOnPhone singleRow={singleRow}>
      {artists.map((artist) => (
        <TopArtistTile
          key={artist.name}
          name={artist.libraryArtist?.name ?? artist.name}
          meta={listensLabel(artist.listenCount)}
          coverArtId={artist.libraryArtist?.coverArtId ?? null}
          inLibrary={artist.libraryArtist !== null}
          explorable={onExploreArtist !== undefined}
          width={tileWidth}
          onPress={() => (artist.libraryArtist ? onOpenArtist(artist.libraryArtist.id) : onExploreArtist?.(artist.name))}
        />
      ))}
    </MediaCollection>
  )
}
