import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestableAlbumItem } from '@/interfaces/api/requests/SearchRequestablesDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface RequestableAlbumRowProps {
  album: RequestableAlbumItem
  /** False once the weekly allowance is used */
  canRequest: boolean
  /** The album being requested, so only its buttons spin */
  pending: boolean
  onRequest: (_album: RequestableAlbumItem) => void
  onChooseRelease: (_album: RequestableAlbumItem) => void
  onOpenLibraryAlbum: (_albumId: string) => void
}

/** An album Lidarr found: Request (automatic search) or Choose release, unless it's in or on its way */
export default function RequestableAlbumRow({ album, canRequest, pending, onRequest, onChooseRelease, onOpenLibraryAlbum }: RequestableAlbumRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { isDesktop } = useResponsive()
  const meta = [album.artistName, album.year, album.albumType].filter((part) => part !== null && part !== '').join(' · ')

  return (
    <View style={styles.row}>
      <Cover coverArtId={null} imageUrl={album.coverUrl} size={52} radius={4} />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{album.title}</Text>
        <Text style={styles.rowMeta} numberOfLines={1}>{meta}</Text>
      </View>
      {album.libraryAlbumId !== null && (
        <Button label="In your library" icon="check" onPress={() => album.libraryAlbumId !== null && onOpenLibraryAlbum(album.libraryAlbumId)} />
      )}
      {album.libraryAlbumId === null && album.requestId !== null && <Text style={styles.badge}>REQUESTED</Text>}
      {album.libraryAlbumId === null && album.requestId === null && (
        <View style={[styles.rowActions, !isDesktop && styles.rowActionsCompact]}>
          <Button label="Request" variant="primary" icon="download" onPress={() => onRequest(album)} disabled={!canRequest || pending} loading={pending} />
          <Button label={isDesktop ? 'Choose release' : 'Choose'} onPress={() => onChooseRelease(album)} disabled={!canRequest || pending} />
        </View>
      )}
    </View>
  )
}
