// Resolved per platform by Metro: useContextMenuProps.web.ts (right-click) / useContextMenuProps.native.ts (long-press)
import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { PressableProps } from 'react-native'

/**
 * Props that open a context menu from a Pressable: right-click on the web (anchored at the pointer), long-press on
 * Android (no anchor, so the caller shows its sheet). Pass undefined for nothing.
 */
export declare function useContextMenuProps(onOpen: ((_anchor: MenuAnchor | null) => void) | undefined): PressableProps
