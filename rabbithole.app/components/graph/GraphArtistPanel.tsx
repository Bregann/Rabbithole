import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import StateView from '@/components/common/StateView'
import TopTrackRow from '@/components/graph/TopTrackRow'
import { fansLabel, ringLabel } from '@/helpers/ui/graphHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { GraphArtistItem } from '@/interfaces/api/discover/GetArtistGraphDto'
import { TopTrackItem } from '@/interfaces/api/discover/GetArtistTopTracksDto'
import { makeGraphStyles } from '@/styles/graphStyles'
import { Text, View } from 'react-native'

interface GraphArtistPanelProps {
  artist: GraphArtistItem
  tracks: TopTrackItem[] | undefined
  tracksError: Error | null
  playingTrackId: number | null
  requestsEnabled: boolean
  isCentre: boolean
  onTogglePreview: (_trackId: number) => void
  onRequest: () => void
  onRequestTrackAlbum: (_track: TopTrackItem) => void
  onOpenLibrary: (_artistId: string) => void
  onCentre: () => void
}

/** The chosen artist: previews of their top tracks, and Request or Open in library */
export default function GraphArtistPanel(props: GraphArtistPanelProps) {
  const styles = useThemedStyles(makeGraphStyles)
  const { isDesktop } = useResponsive()
  const { artist, tracks, tracksError, playingTrackId, requestsEnabled, isCentre } = props
  const library = artist.libraryArtist

  return (
    <View style={[styles.panel, !isDesktop && styles.panelCompact]}>
      <View style={styles.panelTop}>
        <Cover coverArtId={null} imageUrl={artist.pictureUrl} size={72} radius={36} fallbackIcon="person" />
        <View style={styles.panelText}>
          <Text style={styles.panelKicker}>{library !== null ? 'IN YOUR LIBRARY' : ringLabel(artist.ring)}</Text>
          <Text style={styles.panelName} numberOfLines={2}>{artist.name}</Text>
          <Text style={styles.panelMeta}>{fansLabel(artist.fanCount)}</Text>
        </View>
      </View>

      <View style={styles.panelActions}>
        {library !== null && <Button label="Open in library" icon="person" onPress={() => props.onOpenLibrary(library.id)} />}
        {library === null && requestsEnabled && <Button label="Request" variant="primary" icon="download" onPress={props.onRequest} />}
        {!isCentre && <Button label="Explore from here" icon="graph" onPress={props.onCentre} />}
      </View>

      <Text style={styles.panelHeading}>TOP TRACKS · 30 SECOND PREVIEWS</Text>
      {tracksError !== null && <StateView kind="error" message={tracksError.message} />}
      {tracks === undefined && tracksError === null && <StateView kind="loading" />}
      {tracks !== undefined && tracks.length === 0 && <Text style={styles.panelMeta}>DEEZER HAS NO TRACKS FOR THEM</Text>}
      {tracks !== undefined && (
        <View>
          {tracks.map((track) => (
            <TopTrackRow
              key={track.deezerId}
              track={track}
              playing={playingTrackId === track.deezerId}
              onTogglePreview={() => props.onTogglePreview(track.deezerId)}
              onRequestAlbum={requestsEnabled ? () => props.onRequestTrackAlbum(track) : undefined}
            />
          ))}
        </View>
      )}
    </View>
  )
}
