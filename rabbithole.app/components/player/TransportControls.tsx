import IconButton from '@/components/common/IconButton'
import { useTheme } from '@/context/themeContext'
import { SKIP_BACK_SECONDS, SKIP_FORWARD_SECONDS } from '@/helpers/ui/podcastHelper'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RepeatMode } from '@/interfaces/player/RepeatMode'
import { makePlayerStyles } from '@/styles/playerStyles'
import { ActivityIndicator, View } from 'react-native'

interface TransportControlsProps {
  size: 'bar' | 'large'
  isPlaying: boolean
  isBuffering: boolean
  shuffle: boolean
  repeat: RepeatMode
  disabled: boolean
  /** A podcast episode: skip back and forward take the places of shuffle and repeat */
  spokenWord?: boolean
  /**
   * A station plays in its own order, with the host's breaks in the right places, so there's no shuffle: a Stop button
   * takes its place, to tune out
   */
  station?: boolean
  onTogglePlay: () => void
  onNext: () => void
  onPrevious: () => void
  onToggleShuffle: () => void
  onCycleRepeat: () => void
  onSkipBack?: () => void
  onSkipForward?: () => void
  onStop?: () => void
}

const repeatLabels: Record<RepeatMode, string> = { off: 'Repeat off', all: 'Repeat all', one: 'Repeat one' }

export default function TransportControls(props: TransportControlsProps) {
  const { size, isPlaying, isBuffering, shuffle, repeat, disabled, spokenWord = false, station = false } = props
  const styles = useThemedStyles(makePlayerStyles)
  const { theme } = useTheme()
  const large = size === 'large'
  const playSize = large ? 72 : 44

  return (
    <View style={[styles.transport, large && styles.transportLarge]}>
      {spokenWord && (
        <IconButton
          icon="skipBack"
          label={`Back ${SKIP_BACK_SECONDS} seconds`}
          onPress={() => props.onSkipBack?.()}
          size={large ? 48 : 40}
          iconSize={large ? 28 : 22}
          disabled={disabled}
        />
      )}
      {station && !spokenWord && (
        <IconButton
          icon="stop"
          label="Stop the station"
          onPress={() => props.onStop?.()}
          size={large ? 48 : 40}
          iconSize={large ? 22 : 18}
          disabled={disabled}
        />
      )}
      {!station && !spokenWord && (
        <IconButton
          icon="shuffle"
          label={shuffle ? 'Shuffle on' : 'Shuffle off'}
          onPress={props.onToggleShuffle}
          size={large ? 48 : 40}
          iconSize={large ? 22 : 18}
          colour={shuffle ? theme.colours.accent : theme.colours.muted}
          disabled={disabled}
        />
      )}
      <IconButton icon="previous" label="Previous" onPress={props.onPrevious} size={large ? 56 : 40} iconSize={large ? 30 : 20} disabled={disabled} />
      <View>
        <IconButton
          icon={isPlaying ? 'pause' : 'play'}
          label={isPlaying ? 'Pause' : 'Play'}
          onPress={props.onTogglePlay}
          variant="solid"
          size={playSize}
          iconSize={large ? 28 : 18}
          disabled={disabled}
        />
        {isBuffering && isPlaying && (
          <ActivityIndicator
            accessibilityLabel="Buffering"
            color={theme.colours.accent}
            style={{ position: 'absolute', top: -4, left: -4, width: playSize + 8, height: playSize + 8 }}
            pointerEvents="none"
          />
        )}
      </View>
      <IconButton icon="next" label="Next" onPress={props.onNext} size={large ? 56 : 40} iconSize={large ? 30 : 20} disabled={disabled} />
      {spokenWord
        ? (
          <IconButton
            icon="skipForward"
            label={`Forward ${SKIP_FORWARD_SECONDS} seconds`}
            onPress={() => props.onSkipForward?.()}
            size={large ? 48 : 40}
            iconSize={large ? 28 : 22}
            disabled={disabled}
          />
        )
        : (
          <IconButton
            icon={repeat === 'one' ? 'repeatOne' : 'repeat'}
            label={repeatLabels[repeat]}
            onPress={props.onCycleRepeat}
            size={large ? 48 : 40}
            iconSize={large ? 22 : 18}
            colour={repeat === 'off' ? theme.colours.muted : theme.colours.accent}
            disabled={disabled}
          />
        )}
    </View>
  )
}
