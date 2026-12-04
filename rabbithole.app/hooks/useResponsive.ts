import { useWindowDimensions } from 'react-native'

// Wide enough for the icon rail, queue panel and player bar
const DESKTOP_MIN_WIDTH = 900

/** Picks the layout by window width, never by platform: a narrow browser gets the phone layout */
export function useResponsive() {
  const { width, height } = useWindowDimensions()
  const isDesktop = width >= DESKTOP_MIN_WIDTH

  return { isDesktop, width, height }
}
