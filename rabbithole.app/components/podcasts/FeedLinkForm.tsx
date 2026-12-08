import Button from '@/components/common/Button'
import TextField from '@/components/common/TextField'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePodcastStyles } from '@/styles/podcastStyles'
import { View } from 'react-native'

interface FeedLinkFormProps {
  value: string
  busy: boolean
  onChange: (_value: string) => void
  onSubmit: () => void
}

/** Follow a podcast by its RSS feed link, for podcasts the directory doesn't list (or when search isn't set up) */
export default function FeedLinkForm({ value, busy, onChange, onSubmit }: FeedLinkFormProps) {
  const styles = useThemedStyles(makePodcastStyles)
  const { isDesktop } = useResponsive()

  return (
    <View style={[styles.linkForm, !isDesktop && styles.linkFormCompact]}>
      <View style={styles.linkField}>
        <TextField
          label="Feed link"
          value={value}
          onChangeText={onChange}
          placeholder="https://example.com/feed.xml"
          autoCapitalize="none"
          autoCorrect={false}
          keyboardType="url"
          returnKeyType="go"
          onSubmitEditing={onSubmit}
        />
      </View>
      <Button label="Follow" icon="link" variant="primary" loading={busy} disabled={busy || value.trim() === ''} onPress={onSubmit} />
    </View>
  )
}
