import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RequestableArtistItem } from '@/interfaces/api/requests/SearchRequestablesDto'
import { makeRequestStyles } from '@/styles/requestStyles'
import { Text, View } from 'react-native'

interface RequestableArtistRowProps {
  artist: RequestableArtistItem
  canRequest: boolean
  pending: boolean
  onRequest: (_artist: RequestableArtistItem) => void
  onOpenLibraryArtist: (_artistId: string) => void
}

/** An artist Lidarr found: requesting one brings in everything by them, or the rest when the library has some */
export default function RequestableArtistRow({ artist, canRequest, pending, onRequest, onOpenLibraryArtist }: RequestableArtistRowProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const meta = [artist.artistType, artist.disambiguation].filter((part) => part !== null && part !== '').join(' · ')

  return (
    <View style={styles.row}>
      <Cover coverArtId={null} imageUrl={artist.imageUrl} size={52} radius={26} fallbackIcon="person" />
      <View style={styles.rowText}>
        <Text style={styles.rowTitle} numberOfLines={1}>{artist.name}</Text>
        <Text style={styles.rowMeta} numberOfLines={1}>{meta === '' ? 'Artist' : meta}</Text>
      </View>
      {artist.libraryArtist !== null && (
        <Button label="In your library" icon="check" onPress={() => artist.libraryArtist !== null && onOpenLibraryArtist(artist.libraryArtist.id)} />
      )}
      {artist.requestId !== null && <Text style={styles.badge}>REQUESTED</Text>}
      {artist.requestId === null && (
        <Button
          label={artist.libraryArtist !== null ? 'Get the rest' : 'Request everything'}
          variant={artist.libraryArtist !== null ? undefined : 'primary'}
          icon="download"
          onPress={() => onRequest(artist)}
          disabled={!canRequest || pending}
          loading={pending}
        />
      )}
    </View>
  )
}
