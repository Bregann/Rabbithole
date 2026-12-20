import Button from '@/components/common/Button'
import IconButton from '@/components/common/IconButton'
import SectionHeader from '@/components/common/SectionHeader'
import OfflineNotice from '@/components/downloads/OfflineNotice'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import EpisodeList from '@/components/podcasts/EpisodeList'
import ConfirmModal from '@/components/modals/ConfirmModal'
import EpisodeToolbar from '@/components/podcasts/EpisodeToolbar'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { podcastQuery } from '@/helpers/api/queryHelper'
import { useMutationDelete } from '@/helpers/mutations/useMutationDelete'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import {
  EpisodeFilter,
  EpisodeSort,
  emptyFilterMessage,
  episodeSorts,
  filterEpisodes,
  hasEpisodeNumbers,
  latestUnplayed,
  nextEpisodeSort,
  podcastMeta,
  sortEpisodes,
} from '@/helpers/ui/podcastHelper'
import { useEpisodeDownload } from '@/hooks/downloads/useEpisodeDownload'
import { useEpisodeActions } from '@/hooks/podcasts/useEpisodeActions'
import { useIsOffline } from '@/hooks/ui/useIsOffline'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RefreshPodcastRequest } from '@/interfaces/api/podcasts/RefreshPodcastRequest'
import { SubscribePodcastDto } from '@/interfaces/api/podcasts/SubscribePodcastDto'
import { SubscribePodcastRequest } from '@/interfaces/api/podcasts/SubscribePodcastRequest'
import { UnsubscribePodcastRequest } from '@/interfaces/api/podcasts/UnsubscribePodcastRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

// Long-running shows have hundreds of episodes; the rest wait for "Show all"
const FIRST_EPISODES = 30

export default function PodcastScreen() {
  const styles = useThemedStyles(makePageStyles)
  const podcastStyles = useThemedStyles(makePodcastStyles)
  const { id } = useLocalSearchParams<{ id: string }>()
  const podcastId = Number(id)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const episodeActions = useEpisodeActions()
  const episodeDownload = useEpisodeDownload()
  const offline = useIsOffline()
  const { data, isLoading, error, refetch } = useQuery({ ...podcastQuery(podcastId), enabled: Number.isInteger(podcastId) })
  const compact = !isDesktop
  const [showAll, setShowAll] = useState(false)
  const [filter, setFilter] = useState<EpisodeFilter>('all')
  const [sort, setSort] = useState<EpisodeSort>('newest')

  const follow = useMutationPost<SubscribePodcastRequest, SubscribePodcastDto>({
    url: '/api/Podcasts/Subscribe',
    invalidateQueries: [[QueryKeys.Podcast], [QueryKeys.Podcasts], [QueryKeys.PodcastSearch]],
    successMessage: 'Following',
  })

  const unfollow = useMutationDelete<UnsubscribePodcastRequest, void>({
    url: '/api/Podcasts/Unsubscribe',
    invalidateQueries: [[QueryKeys.Podcast], [QueryKeys.Podcasts], [QueryKeys.PodcastSearch]],
    successMessage: 'Unfollowed',
  })

  const refresh = useMutationPost<RefreshPodcastRequest, void>({
    url: '/api/Podcasts/RefreshPodcast',
    invalidateQueries: [[QueryKeys.Podcast], [QueryKeys.Podcasts]],
    successMessage: 'Checked for new episodes',
  })

  const episodes = data?.episodes ?? []
  const numbered = hasEpisodeNumbers(episodes)
  // A feed that stops numbering its episodes falls back to the default sort
  const activeSort = episodeSorts(numbered).includes(sort) ? sort : 'newest'
  // Playing queues the unplayed episodes below in this order, whatever the filter shows
  const sortedEpisodes = sortEpisodes(episodes, activeSort)
  const filteredEpisodes = filterEpisodes(sortedEpisodes, filter)
  const shownEpisodes = showAll ? filteredEpisodes : filteredEpisodes.slice(0, FIRST_EPISODES)
  const latest = latestUnplayed(episodes)

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && offline && data === undefined && <OfflineNotice message="None of this podcast's episodes are downloaded, so it can't open until you're back online." />}
      {error !== null && !offline && (
        <StateView
          kind="error"
          title={error instanceof ApiError && error.status === 404 ? 'Podcast not found' : undefined}
          message={error.message}
          onRetry={refetch}
        />
      )}
      {data !== undefined && (
        <>
          <CollectionHeader
            kicker="PODCAST"
            title={data.title}
            subtitle={data.author ?? undefined}
            meta={podcastMeta(data.episodes)}
            coverArtId={data.coverArtId}
            fallbackIcon="podcast"
            compact={compact}
          >
            <Button
              label={latest !== null && latest.positionSeconds > 0 && !latest.isPlayed ? 'Resume latest' : 'Play latest'}
              variant="primary"
              icon="play"
              disabled={latest === null}
              onPress={() => latest && episodeActions.playEpisode(latest, sortedEpisodes)}
            />
            {!offline && (data.isSubscribed
              ? <Button label="Following" icon="check" loading={unfollow.isPending} onPress={() => unfollow.mutate({ podcastId: data.id })} />
              : <Button label="Follow" icon="plus" loading={follow.isPending} onPress={() => follow.mutate({ feedUrl: data.feedUrl })} />)}
            {!offline && (
              <IconButton
                icon="repeat"
                label="Check for new episodes"
                size={44}
                iconSize={20}
                disabled={refresh.isPending}
                onPress={() => refresh.mutate({ podcastId: data.id })}
              />
            )}
          </CollectionHeader>

          {offline && <OfflineNotice message="Only the episodes you've downloaded play until you're back online." />}

          {data.description !== null && <Text style={podcastStyles.description} numberOfLines={compact ? 4 : 3}>{data.description}</Text>}

          <View style={compact ? styles.sectionCompact : styles.section}>
            <SectionHeader number="01" title="Episodes" />
            {episodes.length > 0 && (
              <EpisodeToolbar
                filter={filter}
                sort={activeSort}
                onFilterChange={setFilter}
                onSortPress={() => setSort(nextEpisodeSort(activeSort, numbered))}
              />
            )}
            {filteredEpisodes.length === 0
              ? <StateView kind="empty" message={emptyFilterMessage[episodes.length === 0 ? 'all' : filter]} />
              : (
                <EpisodeList
                  episodes={shownEpisodes}
                  showPodcast={false}
                  currentId={episodeActions.currentId}
                  onPlay={(episode) => episodeActions.playEpisode(episode, sortedEpisodes)}
                  onTogglePlayed={episodeActions.togglePlayed}
                  onDownload={episodeDownload.isSupported ? episodeDownload.press : undefined}
                  onMore={episodeActions.openMore}
                />
              )}
            {shownEpisodes.length < filteredEpisodes.length && (
              <View style={podcastStyles.showAllRow}>
                <Button label={`Show all ${filteredEpisodes.length} episodes`} onPress={() => setShowAll(true)} />
              </View>
            )}
          </View>
        </>
      )}
      <ConfirmModal {...episodeDownload.confirm} />
    </ScrollView>
  )
}
