import CastControl from '@/components/cast/CastControl'
import PlayingOnLabel from '@/components/cast/PlayingOnLabel'
import RemoteControl from '@/components/remote/RemoteControl'
import IconButton from '@/components/common/IconButton'
import LyricsPanel from '@/components/lyrics/LyricsPanel'
import StateView from '@/components/common/StateView'
import NowPlayingArtwork from '@/components/player/NowPlayingArtwork'
import PlayerSeekBar from '@/components/player/PlayerSeekBar'
import PlayerSwipeArea from '@/components/player/PlayerSwipeArea'
import QueueSheet from '@/components/player/QueueSheet'
import SheetSwipeArea from '@/components/player/SheetSwipeArea'
import SpeedControl from '@/components/player/SpeedControl'
import TransportControls from '@/components/player/TransportControls'
import UpNextSheet from '@/components/player/UpNextSheet'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { useTheme } from '@/context/themeContext'
import { lyricsQuery } from '@/helpers/api/queryHelper'
import { hasBylineLink, isLibrarySong, isSpokenWord, playSourceLabel, qualityLabels } from '@/helpers/ui/playerHelper'
import { SKIP_BACK_SECONDS, SKIP_FORWARD_SECONDS } from '@/helpers/ui/podcastHelper'
import { useResponsive } from '@/hooks/ui/useResponsive'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { useCast } from '@/hooks/player/useCast'
import { useSpokenSpeed } from '@/hooks/player/useSpokenSpeed'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useQuery } from '@tanstack/react-query'
import { useLocalSearchParams, useRouter } from 'expo-router'
import { useState } from 'react'
import { LayoutChangeEvent, Pressable, Text, View } from 'react-native'
import { ScrollView } from 'react-native-gesture-handler'
import { useSafeAreaInsets } from 'react-native-safe-area-context'

// Room for the player column (520) and a lyrics column beside it; narrower than this, lyrics take the artwork's place
const LYRICS_BESIDE_MIN_WIDTH = 1000

export default function NowPlayingScreen() {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const router = useRouter()
  const insets = useSafeAreaInsets()
  const { width, height, isDesktop } = useResponsive()
  const player = usePlayer()
  const { quality } = useDeviceSettings()
  const { openSongActions } = useSongActions()
  const cast = useCast()
  const toggleFavourite = useToggleFavourite()
  const { openArtist } = useSongLinks()
  const { speed, setSpeed } = useSpokenSpeed()
  const [queueOpen, setQueueOpen] = useState(false)
  // The page's own width (the desktop's rail and queue panel take part of the window) and the player column's height,
  // which the lyrics beside it match
  const [pageWidth, setPageWidth] = useState(0)
  const [playerHeight, setPlayerHeight] = useState(0)
  const song = player.currentSong
  // In the URL, so the desktop player bar's lyrics button can open the page on them
  const { view } = useLocalSearchParams<{ view?: string }>()
  const spokenWord = isSpokenWord(song)
  // Only library songs have lyrics or a heart; for episodes and audiobooks the speed takes the lyrics button's place
  const librarySong = isLibrarySong(song)
  const showLyrics = view === 'lyrics' && librarySong
  const lyrics = useQuery({ ...lyricsQuery(song?.id ?? ''), enabled: showLyrics && song !== null })
  // As big as fits, leaving room for the controls and the up next sheet (or, on desktop, the player bar)
  const artworkSize = Math.max(180, Math.min(width - 64, height - (isDesktop ? 420 : 470), 420))
  const lyricsBeside = showLyrics && isDesktop && pageWidth >= LYRICS_BESIDE_MIN_WIDTH

  const close = () => (router.canGoBack() ? router.back() : router.navigate('/'))

  return (
    // Anywhere on the screen: swipe down to close, up for the queue (phone only; the desktop has its queue panel).
    // While the queue sheet is open, its own drag closes it instead
    <SheetSwipeArea
      style={styles.nowPlaying}
      enabled={!queueOpen}
      onSwipeDown={close}
      onSwipeUp={isDesktop || song === null ? undefined : () => setQueueOpen(true)}
    >
      {/*
        Gesture handler's ScrollView, so scrolling and the swipe area take turns properly.
        It claims vertical drags even with nothing to scroll, which would swallow swipe down/up, so it only scrolls on
        desktop (on a phone the page fits the screen, and the queue has its own sheet)
      */}
      <ScrollView
        scrollEnabled={isDesktop}
        onLayout={(event: LayoutChangeEvent) => setPageWidth(event.nativeEvent.layout.width)}
        contentContainerStyle={[styles.nowPlayingContent, lyricsBeside && styles.nowPlayingContentWide, { paddingBottom: insets.bottom }]}
      >
        <View style={styles.nowPlayingHeader}>
          <IconButton icon="chevronDown" label="Close player" size={44} iconSize={24} onPress={close} />
          <View style={styles.nowPlayingSource}>
            <Text style={styles.nowPlayingSourceLabel}>{playSourceLabel(player.source)}</Text>
            {player.source !== null && <Text style={styles.nowPlayingSourceName} numberOfLines={1}>{player.source.name}</Text>}
          </View>
          {spokenWord
            ? <SpeedControl speed={speed} large onChange={setSpeed} />
            : (librarySong || song === null) && (
              <IconButton
                icon="lyrics"
                label={showLyrics ? 'Hide lyrics' : 'Show lyrics'}
                size={44}
                iconSize={22}
                colour={showLyrics ? theme.colours.accent : theme.colours.text}
                disabled={song === null}
                onPress={() => router.setParams({ view: showLyrics ? undefined : 'lyrics' })}
              />
            )}
          <RemoteControl size={44} iconSize={22} />
          <CastControl size={44} iconSize={22} />
          <IconButton icon="more" label="More options" size={44} iconSize={22} disabled={song === null} onPress={() => song && openSongActions({ song })} />
        </View>
        {cast.device !== null && <PlayingOnLabel deviceName={cast.device.name} connecting={cast.status === 'connecting'} />}

        <View style={lyricsBeside ? styles.nowPlayingColumns : styles.nowPlayingSingleColumn}>
          <View
            style={lyricsBeside ? styles.nowPlayingPlayerColumn : styles.nowPlayingSingleColumn}
            onLayout={(event: LayoutChangeEvent) => setPlayerHeight(event.nativeEvent.layout.height)}
          >
            {/* The artwork and title swipe sideways to skip; vertical swipes fall through to the whole screen */}
            {song !== null && (
              <PlayerSwipeArea style={styles.nowPlayingSwipe} onNext={player.next} onPrevious={player.previous}>
                {showLyrics && !lyricsBeside
                  ? (
                    <LyricsPanel
                      key={song.id}
                      lyrics={lyrics.data}
                      isError={lyrics.isError}
                      height={artworkSize}
                      large={isDesktop}
                      onRetry={() => lyrics.refetch()}
                      onSeek={player.seek}
                    />
                  )
                  : <NowPlayingArtwork coverArtId={song.coverArtId} size={artworkSize} />}
                <View style={styles.nowPlayingTitleRow}>
                  <View style={styles.nowPlayingTitleText}>
                    <Text style={styles.nowPlayingTitle} numberOfLines={2}>{song.title}</Text>
                    <Pressable
                      accessibilityRole="link"
                      disabled={!hasBylineLink(song)}
                      onPress={() => openArtist(song)}
                    >
                      <Text style={styles.nowPlayingArtist} numberOfLines={1}>{song.artistName}</Text>
                    </Pressable>
                  </View>
                  {librarySong && (
                    <IconButton
                      icon={song.isFavourite ? 'heart' : 'heartOutline'}
                      label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
                      size={44}
                      iconSize={24}
                      colour={song.isFavourite ? theme.colours.accent : theme.colours.muted}
                      onPress={() => toggleFavourite(song)}
                    />
                  )}
                </View>
              </PlayerSwipeArea>
            )}

            {song === null
              ? <StateView kind="empty" title="Nothing playing" message="Pick an album, playlist or song to start." />
              : (
                <>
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
                    spokenWord={spokenWord}
                    station={player.source?.kind === 'station'}
                    onStop={player.stop}
                    onSkipBack={() => player.skipBy(-SKIP_BACK_SECONDS)}
                    onSkipForward={() => player.skipBy(SKIP_FORWARD_SECONDS)}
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
                      onOpenQueue={() => setQueueOpen(true)}
                      onPlayAt={player.playAt}
                    />
                  )}
                </>
              )}
          </View>
          {lyricsBeside && song !== null && (
            <View style={styles.nowPlayingLyricsColumn}>
              <LyricsPanel
                key={song.id}
                lyrics={lyrics.data}
                isError={lyrics.isError}
                height={playerHeight > 0 ? playerHeight : artworkSize}
                large
                onRetry={() => lyrics.refetch()}
                onSeek={player.seek}
              />
            </View>
          )}
        </View>
      </ScrollView>
      {queueOpen && (
        <QueueSheet
          currentSong={song}
          upcoming={player.queue.slice(player.index + 1)}
          upcomingStart={player.index + 1}
          onPlayAt={player.playAt}
          onRemoveAt={player.removeAt}
          onClear={player.clearUpcoming}
          onClose={() => setQueueOpen(false)}
        />
      )}
    </SheetSwipeArea>
  )
}
