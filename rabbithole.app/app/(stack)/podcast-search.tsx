import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import BackButton from '@/components/library/BackButton'
import FeedLinkForm from '@/components/podcasts/FeedLinkForm'
import PodcastSearchResultRow from '@/components/podcasts/PodcastSearchResultRow'
import SearchBox from '@/components/search/SearchBox'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { podcastSearchQuery, podcastsQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { useDebouncedValue } from '@/hooks/ui/useDebouncedValue'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { OpenPodcastDto } from '@/interfaces/api/podcasts/OpenPodcastDto'
import { OpenPodcastRequest } from '@/interfaces/api/podcasts/OpenPodcastRequest'
import { PodcastSearchResultItem } from '@/interfaces/api/podcasts/SearchPodcastsDto'
import { SubscribePodcastDto } from '@/interfaces/api/podcasts/SubscribePodcastDto'
import { SubscribePodcastRequest } from '@/interfaces/api/podcasts/SubscribePodcastRequest'
import { makePageStyles } from '@/styles/pageStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

export default function PodcastSearchScreen() {
  const styles = useThemedStyles(makePageStyles)
  const podcastStyles = useThemedStyles(makePodcastStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const [query, setQuery] = useState('')
  const [feedLink, setFeedLink] = useState('')
  // The feed being followed, so only its button spins
  const [followingUrl, setFollowingUrl] = useState<string | null>(null)
  // The feed being fetched to open its page
  const [openingUrl, setOpeningUrl] = useState<string | null>(null)
  const debouncedQuery = useDebouncedValue(query.trim(), 400)
  const section = isDesktop ? styles.section : styles.sectionCompact

  // Whether the server has a podcast directory to search (the PodcastSearchUrl setting)
  const podcasts = useQuery(podcastsQuery())
  const canSearch = podcasts.data?.canSearch ?? false
  const search = useQuery({ ...podcastSearchQuery(debouncedQuery), enabled: canSearch && debouncedQuery !== '' })

  const follow = useMutationPost<SubscribePodcastRequest, SubscribePodcastDto>({
    url: '/api/Podcasts/Subscribe',
    invalidateQueries: [[QueryKeys.Podcasts], [QueryKeys.Podcast], [QueryKeys.PodcastSearch]],
    successMessage: 'Following',
    onSuccess: (data) => {
      setFollowingUrl(null)
      if (data !== undefined) {
        router.push({ pathname: '/podcast/[id]', params: { id: String(data.podcastId) } })
      }
    },
    onError: () => setFollowingUrl(null),
  })

  const followFeed = (feedUrl: string) => {
    setFollowingUrl(feedUrl)
    follow.mutate({ feedUrl })
  }

  // Opening a podcast Rabbithole doesn't have yet stores it (without following it) so its page can show the episodes
  const open = useMutationPost<OpenPodcastRequest, OpenPodcastDto>({
    url: '/api/Podcasts/OpenPodcast',
    invalidateQueries: [[QueryKeys.PodcastSearch]],
    onSuccess: (data) => {
      setOpeningUrl(null)
      if (data !== undefined) {
        router.push({ pathname: '/podcast/[id]', params: { id: String(data.podcastId) } })
      }
    },
    onError: () => setOpeningUrl(null),
  })

  const openPodcast = (result: PodcastSearchResultItem) => {
    if (result.podcastId !== null) {
      router.push({ pathname: '/podcast/[id]', params: { id: String(result.podcastId) } })
      return
    }

    setOpeningUrl(result.feedUrl)
    open.mutate({ feedUrl: result.feedUrl })
  }

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]} keyboardShouldPersistTaps="handled">
      <BackButton />
      <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Add a podcast</Text>

      {canSearch && (
        <View style={section}>
          <SearchBox value={query} onChange={setQuery} placeholder="Search for a podcast" label="Search for a podcast" />
          {search.isLoading && <StateView kind="loading" />}
          {search.isError && <StateView kind="error" message={search.error.message} onRetry={search.refetch} />}
          {search.data !== undefined && debouncedQuery !== '' && search.data.results.length === 0 && (
            <StateView kind="empty" message={`Nothing found for "${debouncedQuery}". Try another name, or paste the feed link below.`} />
          )}
          {search.data !== undefined && debouncedQuery !== '' && search.data.results.length > 0 && (
            <View>
              {search.data.results.map((result) => (
                <PodcastSearchResultRow
                  key={result.feedUrl}
                  result={result}
                  busy={followingUrl === result.feedUrl}
                  opening={openingUrl === result.feedUrl}
                  onOpen={() => openPodcast(result)}
                  onFollow={() => followFeed(result.feedUrl)}
                />
              ))}
            </View>
          )}
        </View>
      )}

      <View style={section}>
        <SectionHeader title={canSearch ? 'Or paste a feed link' : 'Paste a feed link'} />
        <Text style={podcastStyles.hint}>
          Every podcast has an RSS feed. Look for &quot;RSS&quot; on the podcast&apos;s website, or copy it from another podcast app.
        </Text>
        <FeedLinkForm
          value={feedLink}
          busy={followingUrl === feedLink.trim()}
          onChange={setFeedLink}
          onSubmit={() => feedLink.trim() !== '' && followFeed(feedLink.trim())}
        />
      </View>
    </ScrollView>
  )
}
