import Cover from '@/components/common/Cover'
import IconButton from '@/components/common/IconButton'
import MiniPlayerProgress from '@/components/player/MiniPlayerProgress'
import PlayerSwipeArea from '@/components/player/PlayerSwipeArea'
import { useTheme } from '@/context/themeContext'
import { isLibrarySong, isSpokenWord } from '@/helpers/ui/playerHelper'
import { SKIP_BACK_SECONDS } from '@/helpers/ui/podcastHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { SongItem } from '@/interfaces/api/shared/SongItem'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Pressable, Text, View } from 'react-native'

interface MiniPlayerProps {
  song: SongItem
  isPlaying: boolean
  bottom: number
  onOpen: () => void
  onTogglePlay: () => void
  onToggleFavourite: () => void
  /** Episodes show a 15 second skip back in the heart's place */
  onSkipBack: () => void
  onNext: () => void
  onPrevious: () => void
}

/** The phone's floating player above the tab bar */
export default function MiniPlayer({ song, isPlaying, bottom, onOpen, onTogglePlay, onToggleFavourite, onSkipBack, onNext, onPrevious }: MiniPlayerProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()

  return (
    <View style={[styles.mini, { bottom }]}>
      <PlayerSwipeArea style={styles.miniSwipe} onNext={onNext} onPrevious={onPrevious} onSwipeUp={onOpen}>
        <Pressable style={styles.miniInfo} onPress={onOpen} accessibilityRole="button" accessibilityHint="Opens the player">
          <Cover coverArtId={song.coverArtId} size={42} radius={3} />
          <View style={styles.songText}>
            <Text style={styles.miniTitle} numberOfLines={1}>{song.title}</Text>
            <Text style={styles.miniArtist} numberOfLines={1}>{song.artistName}</Text>
          </View>
        </Pressable>
      </PlayerSwipeArea>
      {isSpokenWord(song)
        ? <IconButton icon="skipBack" label={`Back ${SKIP_BACK_SECONDS} seconds`} onPress={onSkipBack} size={44} colour={theme.colours.muted} />
        : isLibrarySong(song) && (
          <IconButton
            icon={song.isFavourite ? 'heart' : 'heartOutline'}
            label={song.isFavourite ? 'Unfavourite' : 'Favourite'}
            onPress={onToggleFavourite}
            size={44}
            colour={song.isFavourite ? theme.colours.accent : theme.colours.muted}
          />
        )}
      <IconButton icon={isPlaying ? 'pause' : 'play'} label={isPlaying ? 'Pause' : 'Play'} onPress={onTogglePlay} size={44} iconSize={24} />
      <MiniPlayerProgress />
    </View>
  )
}
