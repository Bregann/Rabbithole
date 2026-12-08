import RequestArtistAlbumRow from '@/components/requests/RequestArtistAlbumRow'
import { AlbumGroup, groupCountLabel } from '@/helpers/ui/requestArtistHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestArtistAlbumItem } from '@/interfaces/api/requests/GetRequestArtistDto'
import { makeRequestArtistStyles } from '@/styles/requestArtistStyles'
import { Text, View } from 'react-native'

interface RequestAlbumGroupProps {
  group: AlbumGroup
  /** The foreign id being requested right now */
  pendingId: string | null
  onRequest: (_album: RequestArtistAlbumItem) => void
  onChooseRelease: (_album: RequestArtistAlbumItem) => void
  onOpenReleases: (_requestId: number) => void
  onOpenLibraryAlbum: (_albumId: string) => void
}

/** "Albums 2/5" and its albums, as one panel on a Lidarr artist's page */
export default function RequestAlbumGroup({ group, pendingId, ...actions }: RequestAlbumGroupProps) {
  const styles = useThemedStyles(makeRequestArtistStyles)

  return (
    <View style={styles.group}>
      <View style={styles.groupHeader}>
        <Text style={styles.groupTitle} accessibilityRole="header">{group.title}</Text>
        <Text style={styles.groupCount}>{groupCountLabel(group.albums)}</Text>
      </View>
      {group.albums.map((album) => (
        <RequestArtistAlbumRow key={album.foreignAlbumId} album={album} pending={pendingId === album.foreignAlbumId} {...actions} />
      ))}
    </View>
  )
}
