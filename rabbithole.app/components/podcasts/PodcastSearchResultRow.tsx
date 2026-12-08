import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PodcastSearchResultItem } from '@/interfaces/api/podcasts/SearchPodcastsDto'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { Pressable, Text, View } from 'react-native'

interface PodcastSearchResultRowProps {
  result: PodcastSearchResultItem
  busy: boolean
  /** Opens the podcast's page; only for feeds Rabbithole already has */
  onOpen: () => void
  onFollow: () => void
}

/** A podcast from the directory, with its artwork from the directory until it's followed */
export default function PodcastSearchResultRow({ result, busy, onOpen, onFollow }: PodcastSearchResultRowProps) {
  const styles = useThemedStyles(makePodcastStyles)
  const commonStyles = useThemedStyles(makeCommonStyles)
  const known = result.podcastId !== null

  return (
    <View style={styles.searchResultRow}>
      <Pressable onPress={onOpen} disabled={!known} accessibilityRole={known ? 'link' : undefined} accessibilityLabel={result.title}>
        <Cover coverArtId={null} imageUrl={result.imageUrl} size={56} radius={4} fallbackIcon="podcast" />
      </Pressable>
      <View style={commonStyles.trackText}>
        <Text style={styles.searchResultTitle} numberOfLines={1}>{result.title}</Text>
        {result.author !== null && <Text style={styles.searchResultAuthor} numberOfLines={1}>{result.author}</Text>}
      </View>
      {result.isSubscribed
        ? <Button label="Following" icon="check" onPress={onOpen} />
        : <Button label="Follow" icon="plus" variant="primary" loading={busy} disabled={busy} onPress={onFollow} />}
    </View>
  )
}
