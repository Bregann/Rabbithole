import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ReactNode } from 'react'
import { Modal, Pressable, View } from 'react-native'

interface ModalSheetProps {
  visible: boolean
  /** What a screen reader calls the dialog, usually its title */
  label: string
  onClose: () => void
  /** Room for rows with buttons, such as search results */
  wide?: boolean
  children: ReactNode
}

/** A centred card over a dimmed backdrop; tapping the backdrop closes it */
export default function ModalSheet({ visible, label, onClose, wide, children }: ModalSheetProps) {
  const styles = useThemedStyles(makeCommonStyles)

  return (
    <Modal visible={visible} transparent animationType="fade" onRequestClose={onClose} aria-label={label}>
      <Pressable style={styles.modalBackdrop} onPress={onClose} accessibilityLabel="Close">
        {/* Swallow taps on the card so they don't reach the backdrop */}
        <Pressable style={[styles.modalSheet, wide && styles.modalSheetWide]} onPress={() => {}} accessible={false}>
          <View style={{ gap: 16 }}>{children}</View>
        </Pressable>
      </Pressable>
    </Modal>
  )
}
