import StateView from '@/components/common/StateView'
import RequestableAlbumRow from '@/components/requests/RequestableAlbumRow'
import RequestableArtistRow from '@/components/requests/RequestableArtistRow'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestableAlbumItem, RequestableArtistItem, SearchRequestablesDto } from '@/interfaces/api/requests/SearchRequestablesDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

export interface RequestSearchResultsProps {
  query: string
  results: SearchRequestablesDto | undefined
  loading: boolean
  error: Error | null
  canRequest: boolean
  /** The foreign id being requested right now */
  pendingId: string | null
  onRequestAlbum: (_album: RequestableAlbumItem) => void
  onChooseRelease: (_album: RequestableAlbumItem) => void
  onRequestArtist: (_artist: RequestableArtistItem) => void
  onOpenLibraryAlbum: (_albumId: string) => void
  onOpenLibraryArtist: (_artistId: string) => void
}

/** What Lidarr (MusicBrainz) has for a search: albums first, as those are what most requests are */
export default function RequestSearchResults(props: RequestSearchResultsProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { query, results, loading, error, canRequest, pendingId } = props

  if (query.length < 2) {
    return null
  }

  if (error !== null) {
    return <StateView kind="error" message={error.message} />
  }

  if (results === undefined) {
    return loading ? <StateView kind="loading" /> : null
  }

  if (results.albums.length + results.artists.length === 0) {
    return <StateView kind="empty" title="Nothing found" message={`MusicBrainz has nothing for “${query}”.`} />
  }

  return (
    <View>
      {results.albums.length > 0 && <Text style={styles.resultsHeading}>ALBUMS</Text>}
      {results.albums.map((album) => (
        <RequestableAlbumRow
          key={album.foreignAlbumId}
          album={album}
          canRequest={canRequest}
          pending={pendingId === album.foreignAlbumId}
          onRequest={props.onRequestAlbum}
          onChooseRelease={props.onChooseRelease}
          onOpenLibraryAlbum={props.onOpenLibraryAlbum}
        />
      ))}
      {results.artists.length > 0 && <Text style={styles.resultsHeading}>ARTISTS</Text>}
      {results.artists.map((artist) => (
        <RequestableArtistRow
          key={artist.foreignArtistId}
          artist={artist}
          canRequest={canRequest}
          pending={pendingId === artist.foreignArtistId}
          onRequest={props.onRequestArtist}
          onOpenLibraryArtist={props.onOpenLibraryArtist}
        />
      ))}
    </View>
  )
}
