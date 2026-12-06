import { MenuAnchor } from '@/interfaces/MenuAnchor'
import { PressableProps } from 'react-native'

interface ContextMenuEvent {
  clientX: number
  clientY: number
  preventDefault: () => void
}

/**
 * Right-click opens the menu at the pointer instead of the browser's own menu. react-native-web passes
 * onContextMenu through to the element, but React Native's types don't know it, hence the cast.
 */
export function useContextMenuProps(onOpen: ((_anchor: MenuAnchor | null) => void) | undefined): PressableProps {
  if (onOpen === undefined) {
    return {}
  }

  const onContextMenu = (event: ContextMenuEvent) => {
    event.preventDefault()
    onOpen({ x: event.clientX, y: event.clientY })
  }

  return { onContextMenu } as PressableProps
}
