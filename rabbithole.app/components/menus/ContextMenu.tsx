import { useContextMenuProps } from '@/hooks/ui/useContextMenuProps'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { makeCommonStyles } from '@/styles/commonStyles'
import { ReactNode, useState } from 'react'
import { Modal, Pressable, View, useWindowDimensions } from 'react-native'

interface ContextMenuProps {
  anchor: MenuAnchor
  /** What a screen reader calls the menu, e.g. the song's title */
  label: string
  onClose: () => void
  children: ReactNode
}

const MENU_WIDTH = 240
/** Kept clear of the window's edges */
const EDGE = 8

/**
 * A small menu at the pointer (desktop right-click). It opens down and right of the pointer, and flips up or left
 * when that would run off the window. Clicking or right-clicking anywhere else, or Escape, closes it.
 */
export default function ContextMenu({ anchor, label, onClose, children }: ContextMenuProps) {
  const styles = useThemedStyles(makeCommonStyles)
  const { width, height } = useWindowDimensions()
  // Hidden until measured, so it never shows in the wrong place first
  const [menuHeight, setMenuHeight] = useState<number | null>(null)
  const backdropContextMenu = useContextMenuProps(() => onClose())

  const left = Math.max(EDGE, anchor.x + MENU_WIDTH > width - EDGE ? anchor.x - MENU_WIDTH : anchor.x)
  const opensUp = menuHeight !== null && anchor.y + menuHeight > height - EDGE
  const top = Math.max(EDGE, opensUp && menuHeight !== null ? anchor.y - menuHeight : anchor.y)

  return (
    <Modal visible transparent onRequestClose={onClose} aria-label={label}>
      <Pressable style={styles.contextMenuBackdrop} onPress={onClose} accessibilityLabel="Close menu" {...backdropContextMenu}>
        {/* Swallow clicks between the items so they don't reach the backdrop */}
        <Pressable
          accessible={false}
          onPress={() => {}}
          onLayout={(event) => setMenuHeight(event.nativeEvent.layout.height)}
          style={[styles.contextMenu, { left, top, width: MENU_WIDTH }, menuHeight === null && styles.contextMenuMeasuring]}
        >
          <View accessibilityRole="menu" accessibilityLabel={label}>{children}</View>
        </Pressable>
      </Pressable>
    </Modal>
  )
}
