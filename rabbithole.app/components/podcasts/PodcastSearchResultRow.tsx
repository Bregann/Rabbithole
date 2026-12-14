import Button from '@/components/common/Button'
import Cover from '@/components/common/Cover'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { PodcastSearchResultItem } from '@/interfaces/api/podcasts/SearchPodcastsDto'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { Pressable, Text, View } from 'react-native'

interface PodcastSearchResultRowProps {
  result: PodcastSearchResultItem
  /** Being followed */
  busy: boolean
  /** Being fetched to open its page */
  opening: boolean
  /** Opens the podcast's page, to look through its episodes before following */
  onOpen: () => void
  onFollow: () => void
}

/** A podcast from the directory, with its artwork from the directory until it's followed */
export default function PodcastSearchResultRow({ result, busy, opening, onOpen, onFollow }: PodcastSearchResultRowProps) {
  const styles = useThemedStyles(makePodcastStyles)
  const commonStyles = useThemedStyles(makeCommonStyles)

  return (
    <View style={styles.searchResultRow}>
      <Pressable
        onPress={onOpen}
        disabled={opening}
        // Named from its title and author; the web drops accessibilityState, so busy is an aria prop
        accessibilityRole="link"
        accessibilityHint="Opens the podcast's episodes"
        aria-busy={opening}
        style={({ pressed }) => [styles.searchResultMain, (pressed || opening) && styles.searchResultMainPressed]}
      >
        <Cover coverArtId={null} imageUrl={result.imageUrl} size={56} radius={4} fallbackIcon="podcast" />
        <View style={commonStyles.trackText}>
          <Text style={styles.searchResultTitle} numberOfLines={1}>{result.title}</Text>
          {result.author !== null && <Text style={styles.searchResultAuthor} numberOfLines={1}>{result.author}</Text>}
        </View>
      </Pressable>
      {result.isSubscribed
        ? <Button label="Following" icon="check" onPress={onOpen} />
        : <Button label="Follow" icon="plus" variant="primary" loading={busy} disabled={busy} onPress={onFollow} />}
    </View>
  )
}
