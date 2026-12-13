import Button from '@/components/common/Button'
import CollectionHeader from '@/components/library/CollectionHeader'
import { downloadEverythingState, requestArtistMeta } from '@/helpers/ui/requestArtistHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GetRequestArtistDto } from '@/interfaces/api/requests/GetRequestArtistDto'
import { makeRequestArtistStyles } from '@/styles/requestArtistStyles'
import { Image } from 'expo-image'
import { useState } from 'react'
import { Pressable, Text, View } from 'react-native'

interface RequestArtistHeaderProps {
  artist: GetRequestArtistDto
  compact: boolean
  monitoring: boolean
  requestingEverything: boolean
  onMonitor: () => void
  onRequestEverything: () => void
  onOpenLibraryArtist: (_artistId: string) => void
  onOpenLidarr: (_url: string) => void
}

/** The artist's picture, details and what can be done: monitor new releases, download everything, open the library's copy */
export default function RequestArtistHeader(props: RequestArtistHeaderProps) {
  const { artist, compact, monitoring, requestingEverything } = props
  const styles = useThemedStyles(makeRequestArtistStyles)
  const [expanded, setExpanded] = useState(false)
  const meta = requestArtistMeta(artist)
  const everything = downloadEverythingState(artist)

  return (
    <>
      {artist.fanartUrl !== null && (
        <View style={[styles.banner, compact && styles.bannerCompact]}>
          <Image source={{ uri: artist.fanartUrl }} style={styles.bannerImage} contentFit="cover" accessibilityIgnoresInvertColors />
        </View>
      )}
      <CollectionHeader
        kicker="ARTIST · LIDARR"
        title={artist.name}
        subtitle={artist.disambiguation ?? undefined}
        meta={meta === '' ? 'ARTIST' : meta}
        coverArtId={null}
        imageUrl={artist.imageUrl}
        round
        fallbackIcon="person"
        compact={compact}
      >
        {artist.monitoringNewReleases
          ? <Button label="Monitoring new releases" icon="check" onPress={() => {}} disabled />
          : <Button label="Monitor new releases" icon="plus" onPress={props.onMonitor} loading={monitoring} disabled={monitoring} />}
        {artist.requestId !== null
          ? <Button label="Requested everything" icon="check" onPress={() => {}} disabled />
          : everything !== 'none' && (
            <Button
              label="Download everything"
              variant="primary"
              icon="download"
              onPress={props.onRequestEverything}
              loading={requestingEverything}
              disabled={requestingEverything || everything === 'unmonitored'}
            />
          )}
        {artist.libraryArtistId !== null && (
          <Button label="In your library" icon="library" onPress={() => artist.libraryArtistId !== null && props.onOpenLibraryArtist(artist.libraryArtistId)} />
        )}
        {artist.lidarrUrl !== null && (
          <Button label="Open in Lidarr" icon="chevronRight" onPress={() => artist.lidarrUrl !== null && props.onOpenLidarr(artist.lidarrUrl)} />
        )}
      </CollectionHeader>
      {artist.overview !== null && (
        <View style={styles.overview}>
          <Text style={styles.overviewText} numberOfLines={expanded ? undefined : 4}>{artist.overview}</Text>
          <Pressable onPress={() => setExpanded(!expanded)} accessibilityRole="button" hitSlop={8}>
            <Text style={styles.overviewToggle}>{expanded ? 'LESS' : 'MORE'}</Text>
          </Pressable>
        </View>
      )}
    </>
  )
}
