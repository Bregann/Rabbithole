import Button from '@/components/common/Button'
import TextField from '@/components/common/TextField'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeDiscoverStyles } from '@/styles/discoverStyles'
import { useState } from 'react'
import { Text, View } from 'react-native'

interface LinkListenBrainzCardProps {
  loading: boolean
  onLink: (_username: string) => void
}

/** Discover before ListenBrainz is linked: what it is and where to type the username */
export default function LinkListenBrainzCard({ loading, onLink }: LinkListenBrainzCardProps) {
  const styles = useThemedStyles(makeDiscoverStyles)
  const { isDesktop } = useResponsive()
  const [username, setUsername] = useState('')
  const trimmed = username.trim()

  return (
    <View style={[styles.linkCard, !isDesktop && styles.linkCardCompact]}>
      <Text style={styles.linkTitle}>Link ListenBrainz</Text>
      <Text style={styles.linkMessage}>
        Discover is built from your ListenBrainz account: the playlists it makes for you every week and the artists you&apos;ve
        been playing most. Navidrome can send your plays to ListenBrainz, under Personal in its settings.
      </Text>
      <View style={styles.linkActions}>
        <View style={styles.linkField}>
          <TextField
            label="ListenBrainz username"
            value={username}
            onChangeText={setUsername}
            autoCapitalize="none"
            autoCorrect={false}
            onSubmitEditing={() => trimmed !== '' && onLink(trimmed)}
          />
        </View>
        <Button label="Link" variant="primary" onPress={() => onLink(trimmed)} disabled={trimmed === ''} loading={loading} />
      </View>
    </View>
  )
}
