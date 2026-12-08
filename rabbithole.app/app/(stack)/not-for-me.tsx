import StateView from '@/components/common/StateView'
import NotForMeRow from '@/components/feedback/NotForMeRow'
import BackButton from '@/components/library/BackButton'
import { QueryKeys } from '@/helpers/api/QueryKeys'
import { notForMeQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { UnblockRequest } from '@/interfaces/api/feedback/UnblockRequest'
import { makeFeedbackStyles } from '@/styles/feedbackStyles'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

export default function NotForMeScreen() {
  const styles = useThemedStyles(makePageStyles)
  const feedbackStyles = useThemedStyles(makeFeedbackStyles)
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const router = useRouter()
  const { data, isLoading, error, refetch } = useQuery(notForMeQuery())

  const unblock = useMutationPost<UnblockRequest, void>({
    url: '/api/Feedback/Unblock',
    invalidateQueries: [[QueryKeys.NotForMe], [QueryKeys.Radio], [QueryKeys.MadeForYouPlaylist]],
    successMessage: 'Taken off Not for me',
  })

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, styles.pageCompact, feedbackStyles.content, padding]}>
      <BackButton />
      <View style={styles.section}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact]} accessibilityRole="header">Not for me</Text>
        <Text style={feedbackStyles.intro}>
          Radio, shuffle and Discover leave these out. You can still play them yourself from an album, a playlist or search.
        </Text>
      </View>
      {isLoading && <StateView kind="loading" />}
      {error !== null && <StateView kind="error" message={error.message} onRetry={refetch} />}
      {data !== undefined && data.items.length === 0 && (
        <StateView kind="empty" message="Pick Not for me on a song or an artist you'd rather not hear in radio and shuffle." />
      )}
      {data !== undefined && data.items.length > 0 && (
        <View style={feedbackStyles.list}>
          {data.items.map((item) => (
            <NotForMeRow
              key={item.id}
              item={item}
              onOpen={item.kind === 'Artist' ? () => router.push({ pathname: '/artist/[id]', params: { id: item.navidromeId } }) : null}
              onRemove={() => unblock.mutate({ blockedItemId: item.id })}
            />
          ))}
        </View>
      )}
    </ScrollView>
  )
}
