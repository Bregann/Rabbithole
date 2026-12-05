import { ReactNode, createContext, useContext, useMemo, useState } from 'react'

interface TabSwipeContextType {
  /** True while a finger is on something that scrolls sideways itself */
  swipeLocked: boolean
  lockSwipe: () => void
  unlockSwipe: () => void
}

interface TabSwipeProviderProps {
  children: ReactNode
}

const noop = () => {}

// Outside the tabs (album, artist pages) there's no pager, so locking does nothing
const TabSwipeContext = createContext<TabSwipeContextType>({ swipeLocked: false, lockSwipe: noop, unlockSwipe: noop })

/**
 * Lets sideways scrollers inside the tab pager (Home's shelves) switch the pager's swipe off while they're touched.
 * The native pager would otherwise take every sideways drag, and the shelves could never scroll.
 */
export function TabSwipeProvider({ children }: TabSwipeProviderProps) {
  const [swipeLocked, setSwipeLocked] = useState(false)

  const value = useMemo(() => ({
    swipeLocked,
    lockSwipe: () => setSwipeLocked(true),
    unlockSwipe: () => setSwipeLocked(false),
  }), [swipeLocked])

  return <TabSwipeContext.Provider value={value}>{children}</TabSwipeContext.Provider>
}

export const useTabSwipe = () => useContext(TabSwipeContext)
