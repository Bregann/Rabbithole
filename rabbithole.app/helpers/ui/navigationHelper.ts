import { IconName } from '@/components/common/Icon'

export type NavDestination = 'home' | 'search' | 'discover' | 'library' | 'playlists' | 'settings'

export const navDestinations: { id: NavDestination, label: string, icon: IconName, onRail: boolean, onTabBar: boolean }[] = [
  { id: 'home', label: 'Home', icon: 'home', onRail: true, onTabBar: true },
  { id: 'search', label: 'Search', icon: 'search', onRail: true, onTabBar: true },
  { id: 'discover', label: 'Discover', icon: 'discover', onRail: true, onTabBar: true },
  { id: 'library', label: 'Library', icon: 'library', onRail: true, onTabBar: true },
  { id: 'playlists', label: 'Playlists', icon: 'playlists', onRail: true, onTabBar: false },
]

/** Which rail button / tab to highlight for the current route */
export const activeDestination = (pathname: string, view: unknown): NavDestination | null => {
  if (pathname === '/') {
    return 'home'
  }

  if (pathname.startsWith('/search')) {
    return 'search'
  }

  if (['/discover', '/made-for-you', '/graph', '/requests', '/releases'].some((prefix) => pathname.startsWith(prefix))) {
    return 'discover'
  }

  if (pathname.startsWith('/library')) {
    return view === 'playlists' ? 'playlists' : 'library'
  }

  if (pathname.startsWith('/playlist')) {
    return 'playlists'
  }

  return pathname.startsWith('/settings') ? 'settings' : null
}
