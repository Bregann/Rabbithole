import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ReactNode } from 'react'
import { Modal, Pressable, View } from 'react-native'

interface ModalSheetProps {
  visible: boolean
  onClose: () => void
  children: ReactNode
}

/** A centred card over a dimmed backdrop; tapping the backdrop closes it */
export default function ModalSheet({ visible, onClose, children }: ModalSheetProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onClose}>
      <Pressable style={styles.modalBackdrop} onPress={onClose} accessibilityLabel="Close">
        {/* Swallow taps on the card so they don't reach the backdrop */}
        <Pressable style={styles.modalSheet} onPress={() => {}} accessible={false}>
          <View style={{ gap: 16 }}>{children}</View>
        </Pressable>
      </Pressable>
    </Modal>
  )
}
