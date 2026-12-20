import IconRail from '@/components/layout/IconRail'
import PhoneTabBar from '@/components/layout/PhoneTabBar'
import MiniPlayer from '@/components/player/MiniPlayer'
import PlayerBar from '@/components/player/PlayerBar'
import QueuePanel from '@/components/player/QueuePanel'
import RemoteMiniPlayer from '@/components/remote/RemoteMiniPlayer'
import RemotePlayerBar from '@/components/remote/RemotePlayerBar'
import { useAuth } from '@/context/authContext'
import { usePlayer } from '@/context/playerContext'
import { useRemote } from '@/context/remoteContext'
import { NavDestination, activeDestination } from '@/helpers/ui/navigationHelper'
import { SKIP_BACK_SECONDS } from '@/helpers/ui/podcastHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useDesktopUpdates } from '@/hooks/desktop/useDesktopUpdates'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { TAB_BAR_HEIGHT, makeLayoutStyles } from '@/styles/layoutStyles'
import { useGlobalSearchParams, usePathname, useRouter } from 'expo-router'
import { ReactNode, useState } from 'react'
import { View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'

interface AppShellProps {
  children: ReactNode
}

/**
 * The chrome around every signed-in screen. Desktop: icon rail, queue panel and player bar.
 * Phone: bottom tabs and the floating mini player. `children` (the navigator) keeps the same place in the
 * tree either way, so resizing a browser across the breakpoint never remounts the screens.
 */
export default function AppShell({ children }: AppShellProps) {
  const styles = useThemedStyles(makeLayoutStyles)
  const { user } = useAuth()
  const { isDesktop } = useResponsive()
  const insets = useSafeAreaInsets()
  const pathname = usePathname()
  const { view } = useGlobalSearchParams()
  const router = useRouter()
  const player = usePlayer()
  const remote = useRemote()
  const controlled = remote.controlled
  const toggleFavourite = useToggleFavourite()
  const [queueOpen, setQueueOpen] = useState(true)
  const desktopUpdates = useDesktopUpdates()
  const updateReady = desktopUpdates.status?.state === 'ready' ? desktopUpdates.status.newVersion : null

  const signedIn = user !== null
  const desktopChrome = signedIn && isDesktop
  const phoneChrome = signedIn && !isDesktop && pathname !== '/now-playing'
  const active = activeDestination(pathname, view)

  const navigate = (destination: NavDestination) => {
    switch (destination) {
      case 'home':
        router.navigate('/')
        break
      case 'search':
        router.navigate('/search')
        break
      case 'discover':
        router.navigate('/discover')
        break
      case 'radio':
        router.navigate('/stations')
        break
      case 'library':
        // Phones have no Playlists tab, so Library opens on playlists there; the desktop rail has a Playlists button of its own
        router.navigate({ pathname: '/library', params: { view: isDesktop ? 'albums' : 'playlists' } })
        break
      case 'playlists':
        router.navigate({ pathname: '/library', params: { view: 'playlists' } })
        break
      case 'podcasts':
        router.navigate('/podcasts')
        break
      case 'audiobooks':
        router.navigate('/audiobooks')
        break
      case 'settings':
        router.navigate('/settings')
        break
    }
  }

  return (
    <View style={[styles.shell, !isDesktop && { paddingTop: insets.top }]}>
      <View style={styles.shellRow}>
        {desktopChrome && (
          <IconRail
            active={active}
            username={user.username}
            onNavigate={navigate}
            updateReady={updateReady}
            onInstallUpdate={desktopUpdates.install}
          />
        )}
        <View style={styles.content}>{children}</View>
        {desktopChrome && queueOpen && (
          <QueuePanel
            currentSong={player.currentSong}
            upcoming={player.queue.slice(player.index + 1)}
            upcomingStart={player.index + 1}
            onPlayAt={player.playAt}
            onRemoveAt={player.removeAt}
            onClear={player.clearUpcoming}
            onClose={() => setQueueOpen(false)}
          />
        )}
      </View>
      {desktopChrome && controlled === null && <PlayerBar queueOpen={queueOpen} onToggleQueue={() => setQueueOpen((open) => !open)} />}
      {desktopChrome && controlled !== null && <RemotePlayerBar device={controlled} onCommand={remote.command} />}
      {phoneChrome && controlled !== null && (
        <RemoteMiniPlayer
          device={controlled}
          bottom={TAB_BAR_HEIGHT + insets.bottom + 8}
          onTogglePlay={() => remote.command(controlled.isPlaying ? 'Pause' : 'Play')}
        />
      )}
      {phoneChrome && controlled === null && player.currentSong !== null && (
        <MiniPlayer
          song={player.currentSong}
          isPlaying={player.isPlaying}
          bottom={TAB_BAR_HEIGHT + insets.bottom + 8}
          onOpen={() => router.push('/now-playing')}
          onTogglePlay={player.togglePlay}
          onNext={player.next}
          onPrevious={player.previous}
          onToggleFavourite={() => player.currentSong && toggleFavourite(player.currentSong)}
          onSkipBack={() => player.skipBy(-SKIP_BACK_SECONDS)}
        />
      )}
      {phoneChrome && <PhoneTabBar active={active} bottomInset={insets.bottom} onNavigate={navigate} />}
    </View>
  )
}
