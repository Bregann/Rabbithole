import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import RecommendedReleaseCard from '@/components/releases/RecommendedReleaseCard'
import ReleaseCard from '@/components/releases/ReleaseCard'
import ReleaseRow from '@/components/releases/ReleaseRow'
import ReleaseTableHeader from '@/components/releases/ReleaseTableHeader'
import SoulseekStatusBar from '@/components/requests/SoulseekStatusBar'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { discoverFeaturesQuery, releasesQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { recommendedRelease, releaseSearchMeta, withSoulseekState } from '@/helpers/ui/requestHelper'
import { useSoulseekStatus } from '@/hooks/requests/useSoulseekStatus'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { ReleaseItem } from '@/interfaces/api/requests/GetReleasesDto'
import { GrabReleaseRequest } from '@/interfaces/api/requests/GrabReleaseRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makeReleaseStyles } from '@/styles/releaseStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function ReleasesScreen() {
  const styles = useThemedStyles(makePageStyles)
  const releaseStyles = useThemedStyles(makeReleaseStyles)
  const router = useRouter()
  const { id } = useLocalSearchParams<{ id: string }>()
  const requestId = Number(id)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()

  const features = useQuery(discoverFeaturesQuery())
  const { data, isLoading, isFetching, error, refetch } = useQuery(releasesQuery(requestId))
  const soulseek = useSoulseekStatus(features.data?.soulseekStatusEnabled === true)

  const grab = useMutationPost<GrabReleaseRequest, void>({
    url: '/api/Requests/GrabRelease',
    invalidateQueries: [[QueryKeys.Requests]],
    successMessage: 'Sent to Lidarr. It will appear in Requests as it downloads',
    onSuccess: () => router.navigate('/requests'),
  })

  const releases = data !== undefined ? withSoulseekState(data.releases, soulseek.status?.state ?? data.soulseek) : []
  const recommended = recommendedRelease(releases)
  const grabbingGuid = grab.isPending ? grab.variables?.guid ?? null : null
  const onGrab = (release: ReleaseItem) => grab.mutate({ requestId, guid: release.guid, indexerId: release.indexerId })
  const compact = !isDesktop

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />

      {isLoading && <StateView kind="loading" title="Searching every indexer" message="Lidarr asks each indexer and Soulseek in turn. This can take a minute." />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? "Can't search for this" : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}

      {data !== undefined && (
        <>
          <View style={[releaseStyles.header, compact && releaseStyles.headerCompact]}>
            <Cover coverArtId={null} imageUrl={data.coverUrl} size={compact ? 84 : 132} radius={6} />
            <View style={releaseStyles.headerText}>
              <Text style={releaseStyles.kicker}>CHOOSE A RELEASE</Text>
              <Text style={[releaseStyles.title, compact && releaseStyles.titleCompact]} accessibilityRole="header" numberOfLines={2}>{data.albumTitle}</Text>
              <Text style={releaseStyles.meta}>{`${data.artistName.toUpperCase()} · ${releaseSearchMeta(data.expectedTrackCount, data.durationSeconds, releases.length)}`}</Text>
              <Button label={isFetching ? 'Searching…' : 'Search again'} icon="refresh" onPress={() => refetch()} disabled={isFetching} style={releaseStyles.searchAgain} />
            </View>
          </View>

          {soulseek.status !== undefined && soulseek.status.state !== 'NotConfigured' && (
            <SoulseekStatusBar state={soulseek.status.state} server={soulseek.status.server} reconnecting={soulseek.reconnecting} onReconnect={soulseek.reconnect} />
          )}

          {releases.length === 0 && <StateView kind="empty" title="No releases found" message="None of Lidarr's indexers has this album. Try again later, or request it and let Lidarr keep looking." />}

          {recommended !== null && (
            <RecommendedReleaseCard release={recommended} expectedTrackCount={data.expectedTrackCount} grabbing={grabbingGuid === recommended.guid} onGrab={onGrab} />
          )}

          {releases.length > 0 && (
            <View style={compact ? styles.sectionCompact : styles.section}>
              <SectionHeader number="01" title="All releases" />
              <View style={releaseStyles.table}>
                {isDesktop && <ReleaseTableHeader />}
                {releases.map((release) => {
                  const Row = isDesktop ? ReleaseRow : ReleaseCard
                  return (
                    <Row
                      key={`${release.indexerId}-${release.guid}`}
                      release={release}
                      expectedTrackCount={data.expectedTrackCount}
                      grabbing={grabbingGuid === release.guid}
                      disabled={grab.isPending}
                      onGrab={onGrab}
                    />
                  )
                })}
              </View>
            </View>
          )}
        </>
      )}
    </ScrollView>
  )
}
