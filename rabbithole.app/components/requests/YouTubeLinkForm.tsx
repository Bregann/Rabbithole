import Button from '@/components/common/Button'
import TextField from '@/components/common/TextField'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeRequestStyles } from '@/styles/requestStyles'
import { View } from 'react-native'

interface YouTubeLinkFormProps {
  value: string
  canDownload: boolean
  downloading: boolean
  onChange: (_value: string) => void
  onDownload: () => void
}

/** Paste a YouTube link and download it. The download job reads what the link is, so nothing waits on yt-dlp here */
export default function YouTubeLinkForm({ value, canDownload, downloading, onChange, onDownload }: YouTubeLinkFormProps) {
  const styles = useThemedStyles(makeRequestStyles)
  const { isDesktop } = useResponsive()
  const submit = () => canDownload && !downloading && onDownload()

  return (
    <View style={[styles.youTubeForm, !isDesktop && styles.youTubeFormCompact]}>
      <View style={styles.youTubeField}>
        <TextField
          placeholder="Paste a YouTube or YouTube Music link"
          value={value}
          onChangeText={onChange}
          autoCapitalize="none"
          autoCorrect={false}
          keyboardType="url"
          returnKeyType="go"
          onSubmitEditing={submit}
        />
      </View>
      <Button label="Download" variant="primary" icon="download" loading={downloading} disabled={!canDownload || downloading} onPress={submit} />
    </View>
  )
}
