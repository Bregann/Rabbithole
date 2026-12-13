import Slider from '@/components/common/Slider'
import { usePlayer, usePlayerProgress } from '@/context/playerContext'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { isOnDevice } from '@/helpers/ui/playerHelper'
import { useCacheStatus } from '@/hooks/player/useCacheStatus'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Text, View } from 'react-native'

interface PlayerSeekBarProps {
  /** 'bar': times either side (desktop); 'large': times and quality underneath (now playing) */
  variant: 'bar' | 'large'
  qualityLabel?: string
}

/** The only part of the player that re-renders with playback progress */
export default function PlayerSeekBar({ variant, qualityLabel }: PlayerSeekBarProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const { position, duration } = usePlayerProgress()
  const { seek, currentSong } = usePlayer()
  const cacheStatus = useCacheStatus(currentSong?.id ?? '')
  const total = duration > 0 ? duration : currentSong?.durationSeconds ?? 0
  // Behind the fill: how much of the song is saved on this device (all of it once cached)
  const saved = isOnDevice(cacheStatus) ? 1 : typeof cacheStatus === 'number' && !Number.isNaN(cacheStatus) ? cacheStatus : undefined
  const slider = (
    <Slider
      label="Seek"
      value={total > 0 ? position / total : 0}
      secondaryValue={saved}
      knobSize={variant === 'large' ? 14 : 12}
      onChange={(fraction) => seek(fraction * total)}
    />
  )

  if (variant === 'large') {
    return (
      <View style={styles.seekColumn}>
        <View style={styles.seekRow}>{slider}</View>
        <View style={styles.seekLabels}>
          <Text style={styles.seekTime}>{formatDuration(position)}</Text>
          {qualityLabel !== undefined && <Text style={styles.qualityLabel}>{qualityLabel}</Text>}
          <Text style={[styles.seekTime, styles.seekTimeEnd]}>{formatDuration(total)}</Text>
        </View>
      </View>
    )
  }

  return (
    <View style={styles.seekRow}>
      <Text style={styles.seekTime}>{formatDuration(position)}</Text>
      {slider}
      <Text style={[styles.seekTime, styles.seekTimeEnd]}>{formatDuration(total)}</Text>
    </View>
  )
}
