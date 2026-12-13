import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import StatusPill from '@/components/requests/StatusPill'
import { albumMeta, albumStateLabel, albumStateTone, canRequestAlbum } from '@/helpers/ui/requestArtistHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestArtistAlbumItem } from '@/interfaces/api/requests/GetRequestArtistDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface RequestArtistAlbumRowProps {
  album: RequestArtistAlbumItem
  /** The album being requested, so only its buttons spin */
  pending: boolean
  onRequest: (_album: RequestArtistAlbumItem) => void
  onChooseRelease: (_album: RequestArtistAlbumItem) => void
  onOpenReleases: (_requestId: number) => void
  onOpenLibraryAlbum: (_albumId: string) => void
}

/**
 * One album on a Lidarr artist's page: what's on disk, and Request (Lidarr searches by itself) or Search (choose a
 * release) while it's missing. Nothing here removes or unmonitors anything.
 */
export default function RequestArtistAlbumRow({ album, pending, onRequest, onChooseRelease, onOpenReleases, onOpenLibraryAlbum }: RequestArtistAlbumRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { isDesktop } = useResponsive()
  const meta = albumMeta(album)
  const unfinished = album.state !== 'Complete'

  return (
    <View style={styles.row}>
      <Cover coverArtId={null} imageUrl={album.coverUrl} size={48} radius={4} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{album.title}</Text>
        <View style={styles.headerRow}>
          {meta !== '' && <Text style={styles.rowMeta} numberOfLines={1}>{meta}</Text>}
          <StatusPill label={albumStateLabel(album)} tone={albumStateTone(album)} />
        </View>
      </View>
      {album.libraryAlbumId !== null && (
        <Button label={isDesktop ? 'In your library' : 'Open'} icon="check" onPress={() => album.libraryAlbumId !== null && onOpenLibraryAlbum(album.libraryAlbumId)} />
      )}
      {unfinished && album.requestId !== null && album.state !== 'Downloading' && (
        <Button label={isDesktop ? 'Choose release' : 'Choose'} icon="search" onPress={() => album.requestId !== null && onOpenReleases(album.requestId)} />
      )}
      {unfinished && album.requestId === null && album.requestedBySomeoneElse && <Text style={styles.badge}>REQUESTED</Text>}
      {canRequestAlbum(album) && (
        <View style={[styles.rowActions, !isDesktop && styles.rowActionsCompact]}>
          <Button label="Request" variant="primary" icon="download" onPress={() => onRequest(album)} disabled={pending} loading={pending} />
          <Button label="Search" icon="search" onPress={() => onChooseRelease(album)} disabled={pending} />
        </View>
      )}
    </View>
  )
}
