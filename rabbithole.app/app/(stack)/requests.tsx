import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import TextField from '@/components/common/TextField'
import BackButton from '@/components/library/BackButton'
import RequestRow from '@/components/requests/RequestRow'
import RequestSearchResults from '@/components/requests/RequestSearchResults'
import SoulseekStatusBar from '@/components/requests/SoulseekStatusBar'
import YouTubeDownloadRow from '@/components/requests/YouTubeDownloadRow'
import YouTubePreview from '@/components/requests/YouTubePreview'
import { discoverFeaturesQuery, requestSearchQuery, requestsQuery, youTubeDownloadsQuery } from '@/helpers/api/queryHelper'
import { allowanceLabel, hasRequestsLeft } from '@/helpers/ui/requestHelper'
import { useRequestActions } from '@/hooks/requests/useRequestActions'
import { useSoulseekStatus } from '@/hooks/requests/useSoulseekStatus'
import { useYouTubeLink } from '@/hooks/requests/useYouTubeLink'
import { useDebouncedValue } from '@/hooks/ui/useDebouncedValue'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { makeRequestStyles } from '@/styles/requestStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { useState } from 'react'
import { ScrollView, Text, View } from 'react-native'

export default function RequestsScreen() {
  const styles = useThemedStyles(makePageStyles)
  const requestStyles = useThemedStyles(makeRequestStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const params = useLocalSearchParams<{ query?: string }>()
  const [text, setText] = useState(params.query ?? '')
  const query = useDebouncedValue(text.trim(), 350)

  const features = useQuery(discoverFeaturesQuery())
  const requests = useQuery(requestsQuery())
  const search = useQuery({ ...requestSearchQuery(query), enabled: query.length >= 2 && requests.data?.enabled === true })
  const soulseek = useSoulseekStatus(features.data?.soulseekStatusEnabled === true)
  const actions = useRequestActions()
  const youTube = useQuery(youTubeDownloadsQuery())
  const youTubeEnabled = youTube.data?.enabled === true
  const youTubeLink = useYouTubeLink(youTubeEnabled)

  const data = requests.data
  const canRequest = data !== undefined && hasRequestsLeft(data.weeklyLimit, data.usedThisWeek)
  const allowance = data?.enabled === true ? allowanceLabel(data.weeklyLimit, data.usedThisWeek, data.nextFreeAt) : null
  const section = isDesktop ? styles.section : styles.sectionCompact
  const openReleases = (requestId: number) => router.push({ pathname: '/releases/[id]', params: { id: String(requestId) } })

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]} keyboardShouldPersistTaps="handled">
      <BackButton />
      <View style={requestStyles.header}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Requests</Text>
        {allowance !== null && (
          <Text style={[requestStyles.allowance, !canRequest && requestStyles.allowanceUsed]}>{allowance}</Text>
        )}
      </View>

      {(requests.isLoading || youTube.isLoading) && <StateView kind="loading" />}
      {requests.isError && <StateView kind="error" message={requests.error.message} onRetry={requests.refetch} />}
      {data?.enabled === false && youTube.data?.enabled === false && (
        <StateView
          kind="empty"
          title="Requests aren't set up"
          message="Add the LidarrUrl and LidarrApiKey settings on the server to request music you don't have, or YouTubeDownloadPath to save songs from YouTube."
        />
      )}

      {soulseek.status !== undefined && soulseek.status.state !== 'NotConfigured' && (
        <SoulseekStatusBar state={soulseek.status.state} server={soulseek.status.server} reconnecting={soulseek.reconnecting} onReconnect={soulseek.reconnect} />
      )}

      {data?.enabled === true && (
        <View style={section}>
          <SectionHeader number="01" title="Request something new" />
          <TextField placeholder="Search for an album or artist" value={text} onChangeText={setText} autoFocus={params.query === undefined && isDesktop} />
          <RequestSearchResults
            query={query}
            results={query.length >= 2 ? search.data : undefined}
            loading={search.isFetching}
            error={search.error}
            canRequest={canRequest}
            {...actions}
          />
        </View>
      )}

      {youTubeEnabled && youTube.data !== undefined && (
        <View style={section}>
          <SectionHeader number={data?.enabled === true ? '02' : '01'} title="From YouTube" />
          <TextField
            placeholder="Paste a YouTube or YouTube Music link"
            value={youTubeLink.text}
            onChangeText={youTubeLink.setText}
            autoCapitalize="none"
            autoCorrect={false}
            keyboardType="url"
          />
          {youTubeLink.notALink && <Text style={requestStyles.youTubeHint}>That isn&apos;t a YouTube link</Text>}
          {youTubeLink.info.isFetching && (
            <>
              <StateView kind="loading" />
              <Text style={requestStyles.youTubeHint}>Reading the link. YouTube can take up to a minute</Text>
            </>
          )}
          {youTubeLink.info.isError && !youTubeLink.info.isFetching && <Text style={requestStyles.youTubeHint}>{youTubeLink.errorMessage}</Text>}
          {youTubeLink.info.data !== undefined && !youTubeLink.notALink && youTubeLink.text.length > 0 && (
            <YouTubePreview info={youTubeLink.info.data} downloading={youTubeLink.downloading} onDownload={youTubeLink.startDownload} />
          )}
          {youTube.data.downloads.length === 0
            ? <Text style={requestStyles.youTubeHint}>Videos are saved as audio into the YouTube folder, and Navidrome adds them to the library.</Text>
            : (
              <View>
                {youTube.data.downloads.map((download) => <YouTubeDownloadRow key={download.id} download={download} />)}
              </View>
            )}
        </View>
      )}

      {data?.enabled === true && (
        <View style={section}>
          <SectionHeader number={youTubeEnabled ? '03' : '02'} title="Your requests" />
          {data.requests.length === 0
            ? <StateView kind="empty" message="Nothing yet. Request an album above, or from Discover and the artist graph." />
            : (
              <View>
                {data.requests.map((request) => <RequestRow key={request.id} request={request} onChooseRelease={openReleases} />)}
              </View>
            )}
        </View>
      )}
    </ScrollView>
  )
}
