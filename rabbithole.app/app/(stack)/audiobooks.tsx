import Button from '@/components/common/Button'
import SectionHeader from '@/components/common/SectionHeader'
import StateView from '@/components/common/StateView'
import OfflineNotice from '@/components/downloads/OfflineNotice'
import BackButton from '@/components/library/BackButton'
import MediaCollection, { SHELF_TILE_WIDTH } from '@/components/media/MediaCollection'
import MediaTile from '@/components/media/MediaTile'
import { audiobooksQuery } from '@/helpers/api/queryHelper'
import { useMutationPost } from '@/helpers/mutations/useMutationPost'
import { audiobookProgressFraction, audiobookProgressLabel } from '@/helpers/ui/audiobookHelper'
import { useIsOffline } from '@/hooks/ui/useIsOffline'
import { usePagePadding } from '@/hooks/ui/usePagePadding'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { AudiobookSummaryItem } from '@/interfaces/api/audiobooks/GetAudiobooksDto'
import { makePageStyles } from '@/styles/pageStyles'
import { useQuery } from '@tanstack/react-query'
import { useRouter } from 'expo-router'
import { ScrollView, Text, View } from 'react-native'

// The scan runs in the background: look again once it's had time to find new books
const RECHECK_AFTER_SCAN_MS = 5000

export default function AudiobooksScreen() {
  const styles = useThemedStyles(makePageStyles)
  const router = useRouter()
  const { isDesktop } = useResponsive()
  const padding = usePagePadding()
  const { data, isLoading, isError, error, refetch } = useQuery(audiobooksQuery())
  const section = isDesktop ? styles.section : styles.sectionCompact
  const offline = useIsOffline()

  const scan = useMutationPost<void, void>({
    url: '/api/Audiobooks/ScanLibrary',
    invalidateQueries: [],
    successMessage: 'Scanning the audiobooks folder',
    onSuccess: () => {
      setTimeout(() => refetch(), RECHECK_AFTER_SCAN_MS)
    },
  })

  const openBook = (book: AudiobookSummaryItem) => router.push({ pathname: '/audiobook/[id]', params: { id: String(book.id) } })
  const renderTile = (book: AudiobookSummaryItem, shelf: boolean) => (
    <MediaTile
      key={book.id}
      title={book.title}
      subtitle={book.author ?? 'Unknown author'}
      meta={audiobookProgressLabel(book)}
      progress={audiobookProgressFraction(book)}
      coverArtId={book.coverArtId}
      fallbackIcon="book"
      width={shelf && !isDesktop ? SHELF_TILE_WIDTH : undefined}
      onPress={() => openBook(book)}
    />
  )

  const hasInProgress = data !== undefined && data.inProgress.length > 0

  return (
    <ScrollView style={styles.screen} contentContainerStyle={[styles.page, !isDesktop && styles.pageCompact, padding]}>
      {!isDesktop && <BackButton />}
      <View style={styles.titleRow}>
        <Text style={[styles.title, !isDesktop && styles.titleCompact, styles.titleFlex]} accessibilityRole="header">Audiobooks</Text>
        {data?.isEnabled === true && !offline && (
          <View style={styles.titleActions}>
            <Button label="Upload" icon="arrowUp" onPress={() => router.push('/audiobook-upload')} />
            <Button label="Scan now" icon="repeat" loading={scan.isPending} onPress={() => scan.mutate()} />
          </View>
        )}
      </View>

      {isLoading && <StateView kind="loading" />}
      {offline && (
        <OfflineNotice
          message={data === undefined ? "You haven't downloaded any audiobooks, so they need a connection." : "Only the audiobooks you've downloaded play until you're back online."}
        />
      )}
      {isError && !offline && <StateView kind="error" message={error.message} onRetry={refetch} />}

      {data !== undefined && !data.isEnabled && (
        <StateView
          kind="empty"
          title="Audiobooks aren't set up"
          message="Mount your audiobooks folder into the API container and add its path as the AudiobooksPath setting."
        />
      )}

      {data !== undefined && data.isEnabled && data.audiobooks.length === 0 && (
        <StateView
          kind="empty"
          title="No audiobooks yet"
          message="Upload a book, or put each book in its own folder (Author/Title) in the audiobooks folder and scan it."
        />
      )}

      {hasInProgress && (
        <View style={section}>
          <SectionHeader number="01" title="Continue listening" />
          <MediaCollection shelfOnPhone>
            {data.inProgress.map((book) => renderTile(book, true))}
          </MediaCollection>
        </View>
      )}

      {data !== undefined && data.audiobooks.length > 0 && (
        <View style={section}>
          <SectionHeader number={hasInProgress ? '02' : '01'} title="All audiobooks" />
          <MediaCollection>
            {data.audiobooks.map((book) => renderTile(book, false))}
          </MediaCollection>
        </View>
      )}
    </ScrollView>
  )
}
