import { useEffect } from 'react'

const STYLE_ID = 'rabbithole-hidden-scrollbars'

/**
 * Hides the browser's scrollbars across the whole app, so the web and desktop app look like the phone app.
 * React Native styles can't reach scrollbars, so this adds one <style> tag to the page. Scrolling still works
 * (wheel, trackpad, touch, keyboard).
 */
export function useHiddenScrollbars(): void {
  useEffect(() => {
    if (document.getElementById(STYLE_ID) !== null) {
      return
    }

    const style = document.createElement('style')
    style.id = STYLE_ID
    // scrollbar-width is the standard (Chromium 121+, Firefox); the -webkit- rule covers older engines
    style.textContent = [
      '* { scrollbar-width: none; }',
      '*::-webkit-scrollbar { display: none; }',
    ].join('\n')
    document.head.appendChild(style)
  }, [])
}
