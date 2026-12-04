import { useTheme } from '@/context/themeContext'
import { Tabs } from 'expo-router'

/**
 * Home, Search and Library keep their own state (scroll position, search text) while you switch between them.
 * The visible navigation (desktop rail or phone tab bar) is drawn by AppShell, because it also shows on
 * album, artist and playlist pages, so the navigator's own tab bar is hidden.
 */
export default function TabsLayout() {
  const { theme } = useTheme()

  return (
    <Tabs
      tabBar={() => null}
      screenOptions={{ headerShown: false, sceneStyle: { backgroundColor: theme.colours.background } }}
    >
      <Tabs.Screen name="index" options={{ title: 'Home' }} />
      <Tabs.Screen name="search" options={{ title: 'Search' }} />
      <Tabs.Screen name="library" options={{ title: 'Library' }} />
    </Tabs>
  )
}
