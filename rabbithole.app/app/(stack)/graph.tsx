import StateView from '@/components/common/StateView'
import ArtistGraphCanvas from '@/components/graph/ArtistGraphCanvas'
import GraphArtistPanel from '@/components/graph/GraphArtistPanel'
import GraphArtistRow from '@/components/graph/GraphArtistRow'
import BackButton from '@/components/library/BackButton'
import ModalSheet from '@/components/modals/ModalSheet'
import RequestModal from '@/components/requests/RequestModal'
import { ApiError } from '@/helpers/api/apiError'
import { artistGraphQuery, discoverFeaturesQuery, topTracksQuery } from '@/helpers/api/queryHelper'
import { graphListOrder } from '@/helpers/ui/graphHelper'
import { usePreview } from '@/hooks/player/usePreview'
import { useRequestModal } from '@/hooks/requests/useRequestModal'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeGraphStyles } from '@/styles/graphStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

export default function GraphScreen() {
  const styles = useThemedStyles(makePageStyles)
  const graphStyles = useThemedStyles(makeGraphStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const params = useLocalSearchParams<{ artist?: string, deezerId?: string }>()
  const deezerArtistId = params.deezerId !== undefined ? Number(params.deezerId) : undefined
  const [chosenId, setChosenId] = useState<number | null>(null)
  const [panelOpen, setPanelOpen] = useState(false)
  const preview = usePreview()
  const requestModal = useRequestModal()

  const features = useQuery(discoverFeaturesQuery())
  const { data: graph, isLoading, error, refetch } = useQuery({
    ...artistGraphQuery({ artistName: params.artist, deezerArtistId }),
    enabled: params.artist !== undefined || deezerArtistId !== undefined,
  })

  const selected = graph === undefined
    ? null
    : [graph.centre, ...graph.artists].find((artist) => artist.deezerId === chosenId) ?? graph.centre
  const tracks = useQuery({ ...topTracksQuery(selected?.deezerId ?? 0), enabled: selected !== null })

  const select = (deezerId: number) => {
    setChosenId(deezerId)
    setPanelOpen(true)
  }

  const centre = (deezerId: number) => {
    setChosenId(null)
    setPanelOpen(false)
    router.setParams({ deezerId: String(deezerId), artist: undefined })
  }

  const panel = selected !== null && (
    <GraphArtistPanel
      artist={selected}
      tracks={tracks.data?.tracks}
      tracksError={tracks.error}
      playingTrackId={preview.playingId}
      requestsEnabled={features.data?.requestsEnabled === true}
      isCentre={graph !== undefined && selected.deezerId === graph.centre.deezerId}
      onTogglePreview={preview.toggle}
      onRequest={() => {
        setPanelOpen(false)
        requestModal.openRequest(selected.name)
      }}
      onRequestTrackAlbum={(track) => {
        setPanelOpen(false)
        requestModal.openSongRequest({ artistName: selected.name, title: track.title, albumName: track.albumTitle })
      }}
      onOpenLibrary={(artistId) => router.push({ pathname: '/artist/[id]', params: { id: artistId } })}
      onCentre={() => centre(selected.deezerId)}
    />
  )

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      <View style={graphStyles.header}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header" numberOfLines={2}>
          {graph !== undefined ? `Around ${graph.centre.name}` : 'Artist graph'}
        </Text>
        <Text style={graphStyles.source}>RELATED ARTISTS FROM DEEZER · TAP ONE TO HEAR IT</Text>
      </View>

      {params.artist === undefined && deezerArtistId === undefined && <StateView kind="empty" message="Open the graph from an artist to see who's like them." />}
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
        <StateView kind="error" title={error instanceof ApiError && error.status === 404 ? 'Artist not found' : undefined} message={error.message} onRetry={refetch} />
      )}

      {graph !== undefined && isDesktop && (
        <View style={graphStyles.layout}>
          <ArtistGraphCanvas graph={graph} selectedId={selected?.deezerId ?? null} onSelect={setChosenId} />
          {panel}
        </View>
      )}

      {graph !== undefined && !isDesktop && (
        <View>
          <GraphArtistRow artist={graph.centre} onPress={() => select(graph.centre.deezerId)} />
          {graphListOrder(graph).map((artist) => <GraphArtistRow key={artist.deezerId} artist={artist} onPress={() => select(artist.deezerId)} />)}
        </View>
      )}

      {!isDesktop && (
        <ModalSheet visible={panelOpen && selected !== null} label={selected?.name ?? 'Artist'} onClose={() => setPanelOpen(false)}>
          {panel}
        </ModalSheet>
      )}

      <RequestModal {...requestModal.modalProps} />
    </ScrollView>
  )
}
