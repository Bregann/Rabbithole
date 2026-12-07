import { TabSwipeProvider, useTabSwipe } from '@/context/tabSwipeContext'
import { useTheme } from '@/context/themeContext'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { TopTabs } from 'expo-router/js-top-tabs'

/**
 * Home, Search, Discover and Library keep their own state (scroll position, search text) while you switch between them.
 * They sit in a pager, so on a phone you can swipe between them as well as using the tab bar. The desktop switches
 * with the rail only. The visible navigation (desktop rail or phone tab bar) is drawn by AppShell, because it also
 * shows on album, artist and playlist pages, so the navigator's own tab bar is hidden.
 */
export default function TabsLayout() {
  return (
    <TabSwipeProvider>
      <SwipeableTabs />
    </TabSwipeProvider>
  )
}

function SwipeableTabs() {
  const { theme } = useTheme()
  const { isDesktop } = useResponsive()
  const { swipeLocked } = useTabSwipe()

  return (
    <TopTabs
      tabBar={() => null}
      screenOptions={{
        // Off while a shelf is being touched, so the shelf scrolls instead (see TabSwipeProvider)
        swipeEnabled: !isDesktop && !swipeLocked,
        animationEnabled: !isDesktop,
        sceneStyle: { backgroundColor: theme.colours.background },
      }}
    >
      <TopTabs.Screen name="index" options={{ title: 'Home' }} />
      <TopTabs.Screen name="search" options={{ title: 'Search' }} />
      <TopTabs.Screen name="discover" options={{ title: 'Discover' }} />
      <TopTabs.Screen name="library" options={{ title: 'Library' }} />
    </TopTabs>
  )
}
