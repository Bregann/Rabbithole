import { IconName } from '@/components/common/Icon'

export type NavDestination = 'home' | 'search' | 'discover' | 'radio' | 'library' | 'playlists' | 'podcasts' | 'audiobooks' | 'settings'

export const navDestinations: { id: NavDestination, label: string, icon: IconName, onRail: boolean, onTabBar: boolean }[] = [
  { id: 'home', label: 'Home', icon: 'home', onRail: true, onTabBar: true },
  { id: 'search', label: 'Search', icon: 'search', onRail: true, onTabBar: true },
  { id: 'discover', label: 'Discover', icon: 'discover', onRail: true, onTabBar: true },
  // Phones reach the radio stations from Home's banner
  { id: 'radio', label: 'Radio', icon: 'radio', onRail: true, onTabBar: false },
  { id: 'library', label: 'Library', icon: 'library', onRail: true, onTabBar: true },
  { id: 'playlists', label: 'Playlists', icon: 'playlists', onRail: true, onTabBar: false },
  // Phones reach podcasts and audiobooks from the Library tab
  { id: 'podcasts', label: 'Podcasts', icon: 'podcast', onRail: true, onTabBar: false },
  { id: 'audiobooks', label: 'Audiobooks', icon: 'book', onRail: true, onTabBar: false },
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

  if (pathname.startsWith('/stations')) {
    return 'radio'
  }

  if (pathname.startsWith('/library')) {
    return view === 'playlists' ? 'playlists' : 'library'
  }

  if (pathname.startsWith('/playlist')) {
    return 'playlists'
  }

  if (pathname.startsWith('/podcast')) {
    return 'podcasts'
  }

  if (pathname.startsWith('/audiobook')) {
    return 'audiobooks'
  }

  return pathname.startsWith('/settings') ? 'settings' : null
}
