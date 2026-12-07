import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import LinkListenBrainzCard from '@/components/discover/LinkListenBrainzCard'
import MadeForYouTile from '@/components/discover/MadeForYouTile'
import TopArtistTile from '@/components/discover/TopArtistTile'
import MediaCollection, { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { discoverQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { listensLabel, madeForYouCoverLabel, madeForYouCoverVariant, madeForYouSubtitle } from '@/helpers/ui/discoverHelper'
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
                <MediaCollection shelfOnPhone>
                  {data.madeForYou.map((playlist) => (
                    <MadeForYouTile
                      key={playlist.id}
                      title={playlist.name}
                      subtitle={madeForYouSubtitle(playlist.kind, playlist.createdAt)}
                      coverLabel={madeForYouCoverLabel(playlist.kind)}
                      coverVariant={madeForYouCoverVariant(playlist.kind)}
                      width={tileWidth}
                      onPress={() => router.push({ pathname: '/made-for-you/[id]', params: { id: playlist.id } })}
                    />
                  ))}
                </MediaCollection>
              )}
          </View>

          <View style={section}>
            <SectionHeader number="02" title="Your top artists this month" />
            {data.topArtists.length === 0
              ? <StateView kind="empty" message="ListenBrainz hasn't worked out your top artists yet. It updates them every day." />
              : (
                <MediaCollection shelfOnPhone>
                  {data.topArtists.map((artist) => (
                    <TopArtistTile
                      key={artist.name}
                      name={artist.libraryArtist?.name ?? artist.name}
                      meta={listensLabel(artist.listenCount)}
                      coverArtId={artist.libraryArtist?.coverArtId ?? null}
                      inLibrary={artist.libraryArtist !== null}
                      width={tileWidth}
                      onPress={() => artist.libraryArtist && router.push({ pathname: '/artist/[id]', params: { id: artist.libraryArtist.id } })}
                    />
                  ))}
                </MediaCollection>
              )}
          </View>
        </>
      )}
    </ScrollView>
  )
}
