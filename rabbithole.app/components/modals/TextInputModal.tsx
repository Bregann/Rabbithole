import Button from '@/components/common/Button'
import ModalSheet from '@/components/modals/ModalSheet'
import TextField from '@/components/common/TextField'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { useState } from 'react'
import { Text, View } from 'react-native'

interface TextInputModalProps {
  title: string
  label: string
  initialValue: string
  confirmLabel: string
  loading?: boolean
  onConfirm: (_value: string) => void
  onClose: () => void
}

/** Mount it only while open (or give it a key) so it starts from initialValue each time */
export default function TextInputModal({ title, label, initialValue, confirmLabel, loading, onConfirm, onClose }: TextInputModalProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const [value, setValue] = useState(initialValue)
  const trimmed = value.trim()

  return (
    <ModalSheet visible label={title} onClose={onClose}>
      <Text style={styles.modalTitle}>{title}</Text>
      <TextField
        label={label}
        value={value}
        onChangeText={setValue}
        autoFocus
        onSubmitEditing={() => trimmed !== '' && onConfirm(trimmed)}
      />
      <View style={styles.modalActions}>
        <Button label="Cancel" onPress={onClose} />
        <Button label={confirmLabel} variant="primary" onPress={() => onConfirm(trimmed)} disabled={trimmed === ''} loading={loading} />
      </View>
    </ModalSheet>
  )
}
