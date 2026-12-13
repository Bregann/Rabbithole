import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import RequestAlbumGroup from '@/components/requests/RequestAlbumGroup'
import RequestArtistHeader from '@/components/requests/RequestArtistHeader'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { requestArtistQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { groupAlbumsByType } from '@/helpers/ui/requestArtistHelper'
import { useRequestActions } from '@/hooks/requests/useRequestActions'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MonitorArtistRequest } from '@/interfaces/api/requests/MonitorArtistRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makeRequestArtistStyles } from '@/styles/requestArtistStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams } from 'expo-router'
import { Linking, ScrollView, Text, View } from 'react-native'

/**
 * An artist's discography as Lidarr has it, like Lidarr's own artist page: Albums, EPs and Singles with the tracks on
 * disk, and ways to get what's missing. Opening an artist Lidarr doesn't have adds them, unmonitored.
 */
export default function RequestArtistScreen() {
  const styles = useThemedStyles(makePageStyles)
  const artistStyles = useThemedStyles(makeRequestArtistStyles)
  const { id } = useLocalSearchParams<{ id: string }>()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()

  const { data, isLoading, error, refetch } = useQuery(requestArtistQuery(id))
  const actions = useRequestActions()
  const monitor = useMutationPost<MonitorArtistRequest, void>({
    url: '/api/RequestArtists/MonitorArtist',
    invalidateQueries: [[QueryKeys.RequestArtist, id]],
    successMessage: 'Lidarr will grab their new releases',
  })

  const groups = data !== undefined ? groupAlbumsByType(data.albums) : []

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" message="Asking Lidarr" />}
      {error !== null && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Artist not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && (
        <>
          <RequestArtistHeader
            artist={data}
            compact={!isDesktop}
            monitoring={monitor.isPending}
            requestingEverything={actions.pendingId === data.foreignArtistId}
            onMonitor={() => monitor.mutate({ foreignArtistId: data.foreignArtistId })}
            onRequestEverything={() => actions.onRequestArtist(data.foreignArtistId)}
            onOpenLibraryArtist={actions.onOpenLibraryArtist}
            onOpenLidarr={(url) => void Linking.openURL(url)}
          />

          <View style={[isDesktop ? styles.section : styles.sectionCompact, artistStyles.groups]}>
            {data.refreshing && <StateView kind="loading" message="Lidarr is fetching their albums" />}
            {!data.refreshing && data.albums.length === 0 && (
              <StateView kind="empty" title="No albums" message="Lidarr has nothing by them that its metadata profile includes." />
            )}
            {groups.map((group) => (
              <RequestAlbumGroup
                key={group.type}
                group={group}
                pendingId={actions.pendingId}
                onRequest={actions.onRequestAlbum}
                onChooseRelease={actions.onChooseRelease}
                onOpenReleases={actions.onOpenReleases}
                onOpenLibraryAlbum={actions.onOpenLibraryAlbum}
              />
            ))}
            {data.albums.some((album) => album.state !== 'Complete') && (
              <Text style={artistStyles.hint}>
                Download everything fetches the monitored albums that are missing; unmonitored ones (like singles that repeat
                an album) are left alone. Request lets Lidarr pick a release by itself; Search shows every release so you can
                choose one.
              </Text>
            )}
          </View>
        </>
      )}
    </ScrollView>
  )
}
