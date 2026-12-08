import Button from '@/components/common/Button'
import IconButton from '@/components/common/IconButton'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import CollectionHeader from '@/components/library/CollectionHeader'
import EpisodeList from '@/components/podcasts/EpisodeList'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { ApiError } from '@/helpers/api/apiError'
import { podcastQuery } from '@/helpers/api/queryHelper'
import { useMutationDelete } from '@/helpers/mutations/useMutationDelete'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { latestUnplayed, podcastMeta } from '@/helpers/ui/podcastHelper'
import { useEpisodeActions } from '@/hooks/podcasts/useEpisodeActions'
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
  const { data, isLoading, error, refetch } = useQuery({ ...podcastQuery(podcastId), enabled: Number.isInteger(podcastId) })
  const compact = !isDesktop
  const [showAll, setShowAll] = useState(false)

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

  const latest = data !== undefined ? latestUnplayed(data.episodes) : null
  const shownEpisodes = data === undefined ? [] : showAll ? data.episodes : data.episodes.slice(0, FIRST_EPISODES)

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, compact && styles.pageCompact, padding]}>
      <BackButton />
      {isLoading && <StateView kind="loading" />}
      {error !== null && (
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
              onPress={() => latest && episodeActions.playEpisode(latest)}
            />
            {data.isSubscribed
              ? <Button label="Following" icon="check" loading={unfollow.isPending} onPress={() => unfollow.mutate({ podcastId: data.id })} />
              : <Button label="Follow" icon="plus" loading={follow.isPending} onPress={() => follow.mutate({ feedUrl: data.feedUrl })} />}
            <IconButton
              icon="repeat"
              label="Check for new episodes"
              size={44}
              iconSize={20}
              disabled={refresh.isPending}
              onPress={() => refresh.mutate({ podcastId: data.id })}
            />
          </CollectionHeader>

          {data.description !== null && <Text style={podcastStyles.description} numberOfLines={compact ? 4 : 3}>{data.description}</Text>}

          <View style={compact ? styles.sectionCompact : styles.section}>
            <SectionHeader number="01" title="Episodes" />
            {data.episodes.length === 0
              ? <StateView kind="empty" message="This podcast's feed has no episodes yet." />
              : (
                <EpisodeList
                  episodes={shownEpisodes}
                  showPodcast={false}
                  currentId={episodeActions.currentId}
                  onPlay={episodeActions.playEpisode}
                  onTogglePlayed={episodeActions.togglePlayed}
                  onMore={episodeActions.openMore}
                />
              )}
            {shownEpisodes.length < data.episodes.length && (
              <View style={podcastStyles.showAllRow}>
                <Button label={`Show all ${data.episodes.length} episodes`} onPress={() => setShowAll(true)} />
              </View>
            )}
          </View>
        </>
      )}
    </ScrollView>
  )
}
