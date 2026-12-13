import Slider from '@/components/common/Slider'
import { formatDuration } from '@/helpers/ui/formatHelper'
import { remotePosition } from '@/helpers/ui/remoteHelper'
import { useNow } from '@/hooks/ui/useNow'
import { useThemedStyles } from '@/hooks/ui/useThemedStyles'
import { RemoteDevice } from '@/interfaces/remote/RemoteDevice'
import { makePlayerStyles } from '@/styles/playerStyles'
import { Text, View } from 'react-native'

interface RemoteSeekBarProps {
  device: RemoteDevice
  onSeek: (_seconds: number) => void
}

/** The controlled device's progress, counted on here between its reports */
export default function RemoteSeekBar({ device, onSeek }: RemoteSeekBarProps) {
  const styles = useThemedStyles(makePlayerStyles)
  const now = useNow(device.isPlaying)
  const total = device.currentSong?.durationSeconds ?? 0
  const position = remotePosition(device, now)

  return (
    <View style={styles.seekRow}>
      <Text style={styles.seekTime}>{formatDuration(position)}</Text>
      <Slider label="Seek" value={total > 0 ? position / total : 0} onChange={(fraction) => onSeek(fraction * total)} />
      <Text style={[styles.seekTime, styles.seekTimeEnd]}>{formatDuration(total)}</Text>
    </View>
  )
}
