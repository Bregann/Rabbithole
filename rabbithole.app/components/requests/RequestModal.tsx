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
  title: string
  /** Why what's shown is being offered, e.g. that a song comes as its whole album */
  note: string | null
  text: string
  allowance: string | null
  onChangeText: (_text: string) => void
  onClose: () => void
}

/** Request something from wherever it turned up (the graph, a made-for-you playlist): Lidarr's results for a search or a song's album */
export default function RequestModal({ visible, title, note, text, allowance, onChangeText, onClose, ...results }: RequestModalProps) {
  const commonStyles = useThemedStyles(makeCommonStyles)
  const styles = useThemedStyles(makeRequestStyles)

  return (
    <ModalSheet visible={visible} label={title} onClose={onClose} wide>
      <Text style={commonStyles.modalTitle}>{title}</Text>
      {allowance !== null && <Text style={styles.allowance}>{allowance}</Text>}
      {note !== null && <Text style={styles.note}>{note}</Text>}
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
