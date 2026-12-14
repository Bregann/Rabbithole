import Button from '@/components/common/Button'
import ModalSheet from '@/components/modals/ModalSheet'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { Text, View } from 'react-native'

interface ConfirmModalProps {
  visible: boolean
  title: string
  message: string
  confirmLabel: string
  loading?: boolean
  onConfirm: () => void
  onClose: () => void
}

export default function ConfirmModal({ visible, title, message, confirmLabel, loading, onConfirm, onClose }: ConfirmModalProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <ModalSheet visible={visible} label={title} onClose={onClose}>
      <Text style={styles.modalTitle}>{title}</Text>
      <Text style={styles.modalMessage}>{message}</Text>
      <View style={styles.modalActions}>
        <Button label="Cancel" onPress={onClose} />
        <Button label={confirmLabel} variant="primary" onPress={onConfirm} loading={loading} />
      </View>
    </ModalSheet>
  )
}
