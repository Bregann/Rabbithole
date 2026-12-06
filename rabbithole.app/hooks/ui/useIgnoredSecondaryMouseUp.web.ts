import { useEffect } from 'react'

/**
 * react-native-web treats the mouse as a touch: it records a left-button mouse-down as a touch start, but any
 * mouse-up as a touch end. A right-click (which opens our context menus) therefore ends a touch that never started,
 * and it logs "Cannot record touch end without a touch start" every time. Stopping right and middle mouse-ups in the
 * capture phase keeps them away from its page-wide listener. Nothing in the app reacts to them: the menus open on
 * the contextmenu event, which still fires.
 */
export function useIgnoredSecondaryMouseUp(): void {
  useEffect(() => {
    const onMouseUp = (event: MouseEvent) => {
      if (event.button !== 0) {
        event.stopPropagation()
      }
    }

    window.addEventListener('mouseup', onMouseUp, true)
    return () => window.removeEventListener('mouseup', onMouseUp, true)
  }, [])
}
