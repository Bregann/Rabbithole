import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import OfflineNotice from '@/components/downloads/OfflineNotice'
import BackButton from '@/components/library/BackButton'
import MediaCollection, { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import ConfirmModal from '@/components/modals/ConfirmModal'
import EpisodeList from '@/components/podcasts/EpisodeList'
import { podcastsQuery } from '@/helpers/api/queryHelper'
import { unplayedLabel } from '@/helpers/ui/podcastHelper'
import { useEpisodeDownload } from '@/hooks/downloads/useEpisodeDownload'
import { useEpisodeActions } from '@/hooks/podcasts/useEpisodeActions'
import { useIsOffline } from '@/hooks/ui/useIsOffline'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function PodcastsScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const episodeActions = useEpisodeActions()
  const episodeDownload = useEpisodeDownload()
  const offline = useIsOffline()
  const onDownload = episodeDownload.isSupported ? episodeDownload.press : undefined
  const { data, isLoading, isError, error, refetch } = useQuery(podcastsQuery())
  const section = isDesktop ? styles.section : styles.sectionCompact
  const openSearch = () => router.push('/podcast-search')

  // Sections are numbered in the order they appear, skipping any that are empty
  const sections = [
    data !== undefined && data.inProgress.length > 0 ? 'inProgress' : null,
    data !== undefined && data.podcasts.length > 0 ? 'podcasts' : null,
    data !== undefined && data.latest.length > 0 ? 'latest' : null,
  ].filter((name) => name !== null)
  const numberOf = (name: string) => String(sections.indexOf(name) + 1).padStart(2, '0')

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      {!isDesktop && <BackButton />}
      <View style={styles.titleRow}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact, styles.titleFlex]} accessibilityRole="header">Podcasts</Text>
        {!offline && <Button label="Add a podcast" icon="plus" onPress={openSearch} />}
      </View>

      {isLoading && <StateView kind="loading" />}
      {offline && (
        <OfflineNotice
          message={data === undefined ? "You haven't downloaded any episodes, so podcasts need a connection." : "Only the episodes you've downloaded play until you're back online."}
        />
      )}
      {isError && !offline && <StateView kind="error" message={error.message} onRetry={refetch} />}

      {data !== undefined && data.podcasts.length === 0 && (
        <StateView
          kind="empty"
          title="No podcasts yet"
          message={data.canSearch ? 'Search for a podcast or paste its feed link to follow it.' : 'Paste a podcast\'s feed link to follow it.'}
        />
      )}

      {data !== undefined && data.inProgress.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('inProgress')} title="Continue listening" />
          <EpisodeList
            episodes={data.inProgress}
            showPodcast
            currentId={episodeActions.currentId}
            onPlay={episodeActions.playEpisode}
            onTogglePlayed={episodeActions.togglePlayed}
            onDownload={onDownload}
            onMore={episodeActions.openMore}
          />
        </View>
      )}

      {data !== undefined && data.podcasts.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('podcasts')} title="Your podcasts" />
          <MediaCollection shelfOnPhone>
            {data.podcasts.map((podcast) => (
              <MediaTile
                key={podcast.id}
                title={podcast.title}
                subtitle={podcast.author ?? ''}
                meta={unplayedLabel(podcast.unplayedCount)}
                coverArtId={podcast.coverArtId}
                fallbackIcon="podcast"
                width={isDesktop ? undefined : SHELF_TILE_WIDTH}
                onPress={() => router.push({ pathname: '/podcast/[id]', params: { id: String(podcast.id) } })}
              />
            ))}
          </MediaCollection>
        </View>
      )}

      {data !== undefined && data.latest.length > 0 && (
        <View style={section}>
          <SectionHeader number={numberOf('latest')} title="Latest episodes" />
          <EpisodeList
            episodes={data.latest}
            showPodcast
            currentId={episodeActions.currentId}
            onPlay={episodeActions.playEpisode}
            onTogglePlayed={episodeActions.togglePlayed}
            onDownload={onDownload}
            onMore={episodeActions.openMore}
          />
        </View>
      )}
      <ConfirmModal {...episodeDownload.confirm} />
    </ScrollView>
  )
}
