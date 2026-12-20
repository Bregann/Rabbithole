import CastControl from '@/components/cast/CastControl'
import IconButton from '@/components/common/IconButton'
import NowPlayingInfo from '@/components/player/NowPlayingInfo'
import PlayerSeekBar from '@/components/player/PlayerSeekBar'
import SpeedButton from '@/components/player/SpeedButton'
import TransportControls from '@/components/player/TransportControls'
import VolumeControl from '@/components/player/VolumeControl'
import RemoteControl from '@/components/remote/RemoteControl'
import { useDeviceSettings } from '@/context/deviceSettingsContext'
import { usePlayer } from '@/context/playerContext'
import { useSongActions } from '@/context/songActionsContext'
import { useTheme } from '@/context/themeContext'
import { isLibrarySong, isSpokenWord, qualityLabels } from '@/helpers/ui/playerHelper'
import { SKIP_BACK_SECONDS, SKIP_FORWARD_SECONDS } from '@/helpers/ui/podcastHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { useSpokenSpeed } from '@/hooks/player/useSpokenSpeed'
import { useToggleFavourite } from '@/hooks/player/useToggleFavourite'
import { useSongLinks } from '@/hooks/ui/useSongLinks'
import { makePlayerStyles } from '@/styles/playerStyles'
import { useGlobalSearchParams, usePathname, useRouter } from 'expo-router'
import { useState } from 'react'
import { Text, View } from 'react-native'

interface PlayerBarProps {
  queueOpen: boolean
  onToggleQueue: () => void
}

/** The desktop/web player along the bottom of the window */
export default function PlayerBar({ queueOpen, onToggleQueue }: PlayerBarProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const router = useRouter()
  const { openSongActions } = useSongActions()
  const player = usePlayer()
  const { quality, volume, setVolume } = useDeviceSettings()
  const toggleFavourite = useToggleFavourite()
  const { openArtist } = useSongLinks()
  const { speed, cycleSpeed } = useSpokenSpeed()
  // Follows the slider while dragging; the saved volume only changes on release
  const [liveVolume, setLiveVolume] = useState<number | null>(null)
  const song = player.currentSong
  const spokenWord = isSpokenWord(song)
  const pathname = usePathname()
  const { view } = useGlobalSearchParams()
  const lyricsOpen = pathname === '/now-playing' && view === 'lyrics'

  return (
    <View style={styles.bar} accessibilityLabel="Player">
      <NowPlayingInfo
        song={song}
        onOpenNowPlaying={() => router.push('/now-playing')}
        onOpenArtist={() => song && openArtist(song)}
        onToggleFavourite={() => song && toggleFavourite(song)}
        onMore={(anchor) => song && openSongActions({ song, anchor })}
      />
      <View style={styles.barCentre}>
        <TransportControls
          size="bar"
          isPlaying={player.isPlaying}
          isBuffering={player.isBuffering}
          shuffle={player.shuffle}
          repeat={player.repeat}
          disabled={song === null}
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
        <PlayerSeekBar variant="bar" />
      </View>
      <View style={styles.barRight}>
        {spokenWord
          ? <SpeedButton speed={speed} onPress={cycleSpeed} />
          : (
            <View style={styles.qualityBadge}>
              <Text style={styles.qualityLabel}>{qualityLabels[quality]}</Text>
            </View>
          )}
        <RemoteControl />
        <CastControl />
        {/* Only library songs have lyrics: not episodes, audiobooks or a station host's clips */}
        {(isLibrarySong(song) || song === null) && (
          <IconButton
            icon="lyrics"
            label={lyricsOpen ? 'Hide lyrics' : 'Show lyrics'}
            disabled={song === null}
            onPress={() => (pathname === '/now-playing'
              ? router.setParams({ view: lyricsOpen ? undefined : 'lyrics' })
              : router.push({ pathname: '/now-playing', params: { view: 'lyrics' } }))}
            colour={lyricsOpen ? theme.colours.accent : theme.colours.muted}
          />
        )}
        <IconButton
          icon="queue"
          label={queueOpen ? 'Hide queue' : 'Show queue'}
          onPress={onToggleQueue}
          colour={queueOpen ? theme.colours.accent : theme.colours.muted}
        />
        <VolumeControl
          volume={liveVolume ?? volume}
          onChanging={setLiveVolume}
          onChange={(value) => {
            setVolume(value)
            setLiveVolume(null)
          }}
        />
      </View>
    </View>
  )
}
