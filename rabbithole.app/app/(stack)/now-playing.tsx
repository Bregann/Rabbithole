import IconButton from '@/components/common/IconButton'
import StateView from '@/components/common/StateView'
import NowPlayingArtwork from '@/components/player/NowPlayingArtwork'
import PlayerSeekBar from '@/components/player/PlayerSeekBar'
import TransportControls from '@/components/player/TransportControls'
import UpNextSheet from '@/components/player/UpNextSheet'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { useTheme } from '@/context/themeContext'
import { playSourceLabel, qualityLabels } from '@/helpers/ui/playerHelper'
import { useResponsive } from '@/hooks/useResponsive'
import { useThemedStyles } from '@/hooks/useThemedStyles'
import { useToggleFavourite } from '@/hooks/useToggleFavourite'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useRouter } from 'expo-router'
import { useState } from 'react'
import { Pressable, ScrollView, Text, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'

export default function NowPlayingScreen() {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const router = useRouter()
  const insets = useSafeAreaInsets()
  const { width, height, isDesktop } = useResponsive()
  const player = usePlayer()
  const { quality } = useDeviceSettings()
  const { openSongActions } = useSongActions()
  const toggleFavourite = useToggleFavourite()
  const [queueExpanded, setQueueExpanded] = useState(false)
  const song = player.currentSong
  // As big as fits, leaving room for the controls and the up next sheet (or, on desktop, the player bar)
  const artworkSize = Math.max(180, Math.min(width - 64, height - (isDesktop ? 420 : 470), 420))

  const close = () => (router.canGoBack() ? router.back() : router.navigate('/'))

  return (
    <View style={styles.nowPlaying}>
      <ScrollView contentContainerStyle={[styles.nowPlayingContent, { paddingBottom: insets.bottom }]}>
        <View style={styles.nowPlayingHeader}>
          <IconButton icon="chevronDown" label="Close player" size={44} iconSize={24} onPress={close} />
          <View style={styles.nowPlayingSource}>
            <Text style={styles.nowPlayingSourceLabel}>{playSourceLabel(player.source)}</Text>
            {player.source !== null && <Text style={styles.nowPlayingSourceName} numberOfLines={1}>{player.source.name}</Text>}
          </View>
          <IconButton icon="more" label="More options" size={44} iconSize={22} disabled={song === null} onPress={() => song && openSongActions({ song })} />
        </View>

        {song === null
          ? <StateView kind="empty" title="Nothing playing" message="Pick an album, playlist or song to start." />
          : (
            <>
              <NowPlayingArtwork coverArtId={song.coverArtId} size={artworkSize} />
              <View style={styles.nowPlayingTitleRow}>
                <View style={styles.nowPlayingTitleText}>
                  <Text style={styles.nowPlayingTitle} numberOfLines={2}>{song.title}</Text>
                  <Pressable
                    accessibilityRole="link"
                    disabled={song.artistId === null}
                    onPress={() => song.artistId && router.push({ pathname: '/artist/[id]', params: { id: song.artistId } })}
                  >
                    <Text style={styles.nowPlayingArtist} numberOfLines={1}>{song.artistName}</Text>
                  </Pressable>
                </View>
                <IconButton
                  icon={song.isFavourite ? 'heart' : 'heartOutline'}
                  label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
                  size={44}
                  iconSize={24}
                  colour={song.isFavourite ? theme.colours.accent : theme.colours.muted}
                  onPress={() => toggleFavourite(song)}
                />
              </View>
              <View style={styles.nowPlayingSeek}>
                <PlayerSeekBar variant="large" qualityLabel={qualityLabels[quality]} />
              </View>
              <TransportControls
                size="large"
                isPlaying={player.isPlaying}
                isBuffering={player.isBuffering}
                shuffle={player.shuffle}
                repeat={player.repeat}
                disabled={false}
                onTogglePlay={player.togglePlay}
                onNext={player.next}
                onPrevious={player.previous}
                onToggleShuffle={player.toggleShuffle}
                onCycleRepeat={player.cycleRepeat}
              />
              {/* The desktop's queue panel already shows what's next */}
              {!isDesktop && (
                <UpNextSheet
                  upcoming={player.queue.slice(player.index + 1)}
                  upcomingStart={player.index + 1}
                  expanded={queueExpanded}
                  onToggleExpanded={() => setQueueExpanded((open) => !open)}
                  onPlayAt={player.playAt}
                  onRemoveAt={player.removeAt}
                  onClear={player.clearUpcoming}
                />
              )}
            </>
          )}
      </ScrollView>
    </View>
  )
}
