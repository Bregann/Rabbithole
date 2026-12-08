import Button from '@/components/common/Button'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { Text, View } from 'react-native'

interface ExploreCardProps {
  /** Artists to start the graph from, usually the user's top artists */
  startingArtists: string[]
  graphEnabled: boolean
  requestsEnabled: boolean
  onOpenGraph: (_artistName: string) => void
  onOpenRequests: () => void
}

/** Ways to find music the library doesn't have: the artist graph and requests */
export default function ExploreCard({ startingArtists, graphEnabled, requestsEnabled, onOpenGraph, onOpenRequests }: ExploreCardProps) {
  const styles = useThemedStyles(makeDiscoverStyles)
  const { isDesktop } = useResponsive()

  return (
    <View style={[styles.linkCard, styles.exploreCard, !isDesktop && styles.linkCardCompact]}>
      <Text style={styles.linkTitle}>Find something new</Text>
      <Text style={styles.linkMessage}>
        {graphEnabled
          ? 'Start from an artist you love and wander out through the artists Deezer says are like them. Hear a preview, then request what you like.'
          : 'Request albums and artists the library doesn’t have yet. Lidarr finds and downloads them.'}
      </Text>
      <View style={styles.exploreActions}>
        {graphEnabled && startingArtists.map((name) => (
          <Button key={name} label={`Around ${name}`} icon="graph" onPress={() => onOpenGraph(name)} />
        ))}
        {requestsEnabled && <Button label="Requests" icon="download" onPress={onOpenRequests} />}
      </View>
    </View>
  )
}
