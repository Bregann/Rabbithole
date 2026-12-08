import Button from '@/components/common/Button'
import TextField from '@/components/common/TextField'
import ModalSheet from '@/components/modals/ModalSheet'
import RequestSearchResults, { RequestSearchResultsProps } from '@/components/requests/RequestSearchResults'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { makeRequestStyles } from '@/styles/requestStyles'
import { ScrollView, Text, View } from 'react-native'

interface RequestModalProps extends RequestSearchResultsProps {
  visible: boolean
  text: string
  allowance: string | null
  onChangeText: (_text: string) => void
  onClose: () => void
}

/** Request something from wherever it turned up (the graph, a made-for-you playlist): Lidarr's results for a search */
export default function RequestModal({ visible, text, allowance, onChangeText, onClose, ...results }: RequestModalProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeRequestStyles)

  return (
    <ModalSheet visible={visible} onClose={onClose} wide>
      <Text style={commonStyles.modalTitle}>Request music</Text>
      {allowance !== null && <Text style={styles.allowance}>{allowance}</Text>}
      <TextField label="SEARCH MUSICBRAINZ" value={text} onChangeText={onChangeText} autoFocus />
      <ScrollView style={styles.modalSheet} keyboardShouldPersistTaps="handled">
        <RequestSearchResults {...results} />
      </ScrollView>
      <View style={commonStyles.modalActions}>
        <Button label="Done" onPress={onClose} />
      </View>
    </ModalSheet>
  )
}
