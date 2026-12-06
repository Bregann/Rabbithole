import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { PressableProps } from 'react-native'

/** Android has no right-click, so a long-press opens the menu (as a sheet: there's no pointer to anchor it to) */
export function useContextMenuProps(onOpen: ((_anchor: MenuAnchor | null) => void) | undefined): PressableProps {
  return onOpen === undefined ? {} : { onLongPress: () => onOpen(null) }
}
