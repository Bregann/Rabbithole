import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import ExploreCard from '@/components/discover/ExploreCard'
import LinkListenBrainzCard from '@/components/discover/LinkListenBrainzCard'
import MadeForYouShelf from '@/components/discover/MadeForYouShelf'
import TopArtistsShelf from '@/components/discover/TopArtistsShelf'
import { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { discoverFeaturesQuery, discoverQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { UpdateListenBrainzUsernameRequest } from '@/interfaces/api/settings/UpdateListenBrainzUsernameRequest'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function DiscoverScreen() {
  const styles = useThemedStyles(makePageStyles)
  const discoverStyles = useThemedStyles(makeDiscoverStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const tileWidth = isDesktop ? undefined : SHELF_TILE_WIDTH
  const { data, isLoading, isError, error, refetch } = useQuery(discoverQuery())
  const { data: features } = useQuery(discoverFeaturesQuery())
  const graphEnabled = features?.graphEnabled === true
  const requestsEnabled = features?.requestsEnabled === true || features?.youTubeEnabled === true
  const openGraph = (artistName: string) => router.push({ pathname: '/graph', params: { artist: artistName } })
  const openRequests = () => router.push('/requests')

  const link = useMutationPost<UpdateListenBrainzUsernameRequest, void>({
    url: '/api/Settings/UpdateListenBrainzUsername',
    invalidateQueries: [[QueryKeys.Discover], [QueryKeys.AccountSettings]],
    successMessage: 'ListenBrainz linked',
  })

  const linked = data !== undefined && data.listenBrainzUsername !== null
  const section = isDesktop ? styles.section : styles.sectionCompact

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]} keyboardShouldPersistTaps="handled">
      <View style={discoverStyles.header}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Discover</Text>
        {linked && <Text style={discoverStyles.source}>{`FROM LISTENBRAINZ · ${data.listenBrainzUsername?.toUpperCase()}`}</Text>}
        {requestsEnabled && (
          <View style={discoverStyles.headerActions}>
            <Button label="Requests" icon="download" onPress={openRequests} />
          </View>
        )}
      </View>

      {isLoading && <StateView kind="loading" />}
      {isError && <StateView kind="error" message={error.message} onRetry={refetch} />}

      {data !== undefined && !linked && (
        <LinkListenBrainzCard loading={link.isPending} onLink={(username) => link.mutate({ username })} />
      )}

      {data !== undefined && linked && (
        <>
          <View style={section}>
            <SectionHeader number="01" title="Made for you" />
            {data.madeForYou.length === 0
              ? <StateView kind="empty" message="ListenBrainz makes these once it has a few weeks of your listening. They arrive on Mondays." />
              : (
                <MadeForYouShelf playlists={data.madeForYou} tileWidth={tileWidth} onOpen={(id) => router.push({ pathname: '/made-for-you/[id]', params: { id } })} />
              )}
          </View>

          <View style={section}>
            <SectionHeader number="02" title="Your top artists this month" />
            {data.topArtists.length === 0
              ? <StateView kind="empty" message="ListenBrainz hasn't worked out your top artists yet. It updates them every day." />
              : (
                <TopArtistsShelf
                  artists={data.topArtists}
                  tileWidth={tileWidth}
                  onOpenArtist={(id) => router.push({ pathname: '/artist/[id]', params: { id } })}
                  onExploreArtist={graphEnabled ? openGraph : undefined}
                />
              )}
          </View>
        </>
      )}

      {data !== undefined && (graphEnabled || requestsEnabled) && (
        <View style={section}>
          <SectionHeader number={linked ? '03' : '01'} title="Beyond your library" />
          <ExploreCard
            startingArtists={data.topArtists.slice(0, 3).map((artist) => artist.libraryArtist?.name ?? artist.name)}
            graphEnabled={graphEnabled && data.topArtists.length > 0}
            requestsEnabled={requestsEnabled}
            onOpenGraph={openGraph}
            onOpenRequests={openRequests}
          />
        </View>
      )}
    </ScrollView>
  )
}
